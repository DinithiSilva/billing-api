using BillingApi.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace BillingApi.Tests;

// Starts a real SQL Server in Docker and runs the API in memory against it.
public class BillingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string ApiKey = "test-key";

    private readonly MsSqlContainer _sql =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Development makes Program.cs apply the migrations on startup.
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Billing", _sql.GetConnectionString());
        builder.UseSetting("ApiKey:Key", ApiKey);
    }

    public HttpClient CreateAuthorizedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
        return client;
    }

    // Children first, because the foreign keys block deleting a parent row.
    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        await db.Invoices.ExecuteDeleteAsync();
        await db.Subscriptions.ExecuteDeleteAsync();
        await db.Customers.ExecuteDeleteAsync();
        await db.Plans.ExecuteDeleteAsync();
    }

    public Task InitializeAsync() => _sql.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }
}