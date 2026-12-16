using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using YardLedger.Api.Billing;
using YardLedger.Api.Electricity;
using YardLedger.Api.Errors;
using YardLedger.Api.Health;
using YardLedger.Api.Payments;
using YardLedger.Api.Rentals;
using YardLedger.Api.Security;
using YardLedger.Api.Statements;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Billing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddAuthentication(ApiKeyHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, ApiKeyHandler>(
        ApiKeyHandler.SchemeName, _ => { });

builder.Services.AddAuthorization();

builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer<ApiKeyDocumentTransformer>());
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>(
        "database", timeout: TimeSpan.FromSeconds(10));
builder.Services.AddDbContext<LedgerDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("YardLedger")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<BillingRun>();
builder.Services.AddScoped<ArrearsReminderRun>();

if (builder.Configuration.GetValue<bool>("Billing:RunInBackground"))
    builder.Services.AddHostedService<BillingWorker>();

if (builder.Configuration.GetValue<bool>("Arrears:RunInBackground"))
    builder.Services.AddHostedService<ArrearsReminderWorker>();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready");

var api = app.MapGroup("/api/v1").RequireAuthorization();
api.MapRentalEndpoints();
api.MapDepositSettlementEndpoints();
api.MapElectricityEndpoints();
api.MapPaymentEndpoints();
api.MapStatementEndpoints();
api.MapArrearsReminderEndpoints();
api.MapPost("/billing-runs", (BillingRun run, CancellationToken ct) => run.RunAsync(ct));

app.Run();
