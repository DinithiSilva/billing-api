using System.Text.Json.Serialization;
using BillingApi.Auth;
using BillingApi.Data;
using BillingApi.Errors;
using BillingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

// Program.cs is both the "main" method and the Spring @Configuration classes.
// Part 1 registers services in the DI container (like @Bean definitions).
// Part 2 builds the HTTP pipeline (like the servlet filter chain).
var builder = WebApplication.CreateBuilder(args);   

// ---------- Part 1: services ----------

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// EF Core + SQL Server. The connection string comes from configuration:
// appsettings.json -> appsettings.{Environment}.json -> environment variables (later wins),
// much like application.yml + profiles in Spring Boot.
builder.Services.AddDbContext<BillingDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Billing")));

// Lifetimes: Scoped = one per HTTP request, Singleton = one for the app, Transient = new each time.
builder.Services.AddScoped<SubscriptionService>();
builder.Services.AddScoped<BillingService>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddSingleton(TimeProvider.System);   // injectable clock, so tests can fake "now"

// Errors -> RFC 9457 problem details JSON
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// API key authentication. The key is read from the "ApiKey:Key" config value.
builder.Services.AddAuthentication(ApiKeyOptions.SchemeName)
    .AddScheme<ApiKeyOptions, ApiKeyAuthenticationHandler>(ApiKeyOptions.SchemeName,
        o => o.Key = builder.Configuration["ApiKey:Key"] ?? "");

// Secure by default: every endpoint needs an authenticated caller unless it opts out
// with AllowAnonymous (like .anyRequest().authenticated() in a SecurityFilterChain).
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Health check that also pings the database
builder.Services.AddHealthChecks().AddDbContextCheck<BillingDbContext>("database");

// OpenAPI document (generated at /openapi/v1.json), with the API key declared so Swagger UI
// shows an "Authorize" button.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Billing API";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[ApiKeyOptions.SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = ApiKeyOptions.HeaderName,
            Description = "API key sent in the X-Api-Key header",
        };
        document.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(ApiKeyOptions.SchemeName, document)] = []
            }
        ];
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// ---------- Part 2: HTTP pipeline (order matters, like filter order) ----------

app.UseExceptionHandler();
app.UseStatusCodePages();   // gives empty 401/404 responses a problem-details body

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "Billing API v1"));   // at /swagger

    // Apply pending migrations on startup, for local development only.
    // In Azure, migrations run from the CI/CD pipeline instead (Day 4).
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<BillingDbContext>().Database.Migrate();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();

// Lets the test project (Day 2) reference this class with WebApplicationFactory<Program>.
public partial class Program;
