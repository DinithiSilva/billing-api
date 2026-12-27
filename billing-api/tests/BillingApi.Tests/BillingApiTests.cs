using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BillingApi.Contracts;
using BillingApi.Domain;

namespace BillingApi.Tests;

public class BillingApiTests(BillingApiFactory factory) : IClassFixture<BillingApiFactory>, IAsyncLifetime
{
    // The API sends enums as text ("Issued"), so the tests must read them the same way.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = factory.CreateAuthorizedClient();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();   // runs before each test
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Request_without_api_key_returns_401()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/customers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Creating_customer_with_existing_email_returns_409()
    {
        await CreateCustomerAsync("sam@example.com");

        var response = await _client.PostAsJsonAsync("/customers",
            new CreateCustomerRequest("Another Sam", "SAM@example.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Running_billing_twice_creates_only_one_invoice()
    {
        var customer = await CreateCustomerAsync("sam@example.com");
        var plan = await CreatePlanAsync("STARTER", 30m);
        await SubscribeAsync(customer.Id, plan.Id);

        var first = await RunBillingAsync(2026, 1);
        var second = await RunBillingAsync(2026, 1);

        Assert.Equal(1, first.InvoicesCreated);
        Assert.Equal(0, second.InvoicesCreated);
        Assert.Equal(1, second.AlreadyInvoiced);

        var invoice = Assert.Single(await GetInvoicesAsync(customer.Id));
        Assert.Equal(30m, invoice.Amount);
    }

    [Fact]
    public async Task Cancelled_subscription_is_not_billed()
    {
        
        var customer = await CreateCustomerAsync("sam@example.com");
        var plan = await CreatePlanAsync("STARTER", 30m);
        var subscription = await SubscribeAsync(customer.Id, plan.Id);
        await CancelSubscriptionAsync(subscription.Id);

        var billing = await RunBillingAsync(2026, 1);

        
        Assert.Equal(0, billing.InvoicesCreated);
        Assert.Empty(await GetInvoicesAsync(customer.Id));

    }

    [Fact]
    public async Task A_plan_change_only_affects_next_invoice()
    {
        
        var customer = await CreateCustomerAsync("sam@example.com");
        var plan1 = await CreatePlanAsync("STARTER", 30m);
        var subscription = await SubscribeAsync(customer.Id, plan1.Id);
        await RunBillingAsync(2026, 1);     

        var plan2 = await CreatePlanAsync("SECOND", 60m);
        await ChangePlanForSunscriptionAsync(subscription.Id, plan2.Id);
        await RunBillingAsync(2026, 2);

        var invoices = await GetInvoicesAsync(customer.Id);

        Assert.Equal([60m, 30m], invoices.Select(i => i.Amount));
    }

    [Fact]
    public async Task Paying_an_invoice_twice_returns_409()
    {
        var customer = await CreateCustomerAsync("sam@example.com");
        var plan = await CreatePlanAsync("STARTER", 30m);
        await SubscribeAsync(customer.Id, plan.Id);
        await RunBillingAsync(2026, 1);
        var invoice = Assert.Single(await GetInvoicesAsync(customer.Id));

        var paid = await PayInvoiceAsync(invoice.Id);
        var secondAttempt = await _client.PostAsync($"/invoices/{invoice.Id}/pay", null);

        Assert.Equal(InvoiceStatus.Paid, paid.Status);
        Assert.Equal(HttpStatusCode.Conflict, secondAttempt.StatusCode);
    }
        

    // ---------- helpers ----------

    private Task<CustomerResponse> CreateCustomerAsync(string email) =>
        PostAsync<CustomerResponse>("/customers", new CreateCustomerRequest("Test Customer", email));

    private Task<PlanResponse> CreatePlanAsync(string code, decimal price) =>
        PostAsync<PlanResponse>("/plans", new CreatePlanRequest(code, code, price, "AUD"));

    private Task<SubscriptionResponse> SubscribeAsync(int customerId, int planId) =>
        PostAsync<SubscriptionResponse>("/subscriptions",
            new CreateSubscriptionRequest(customerId, planId, new DateOnly(2026, 1, 1)));

    private Task<BillingRunResponse> RunBillingAsync(int year, int month) =>
        PostAsync<BillingRunResponse>("/billing/run", new RunBillingRequest(year, month));

    private async Task<List<InvoiceResponse>> GetInvoicesAsync(int customerId) =>
        (await _client.GetFromJsonAsync<List<InvoiceResponse>>($"/invoices?customerId={customerId}", Json))!;
        
    private Task<SubscriptionResponse> CancelSubscriptionAsync(int subscriptionId) =>
        PostAsync<SubscriptionResponse>($"/subscriptions/{subscriptionId}/cancel");

    private Task<SubscriptionResponse> ChangePlanForSunscriptionAsync(int subscriptionId, int planId) =>
        PostAsync<SubscriptionResponse>($"/subscriptions/{subscriptionId}/change-plan", new ChangePlanRequest(planId));

        
    private Task<InvoiceResponse> PayInvoiceAsync(int invoiceId) =>
        PostAsync<InvoiceResponse>($"/invoices/{invoiceId}/pay");

    private async Task<T> PostAsync<T>(string url, object? body = null)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }
}