using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YardLedger.Domain.Electricity;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Billing;

namespace YardLedger.Tests.Billing;

public class BillingRunTests : IAsyncLifetime
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private Guid _leaseId;

    public async Task InitializeAsync()
    {
        var connection = await TestDatabase.NewConnectionStringAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:YardLedger", connection);
            host.UseSetting("Database:MigrateOnStartup", "true");
            host.UseSetting("Security:ApiKey", TestApiKey.Value);
        });
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey.Value);

        var property = new Property("Test yard", "1 Test Street");
        var unit = new Unit(property.Id, "Room 1");
        var lease = new Lease(unit.Id, new DateOnly(2026, 1, 1), null, 150_000, 0, "ROOM1");
        _leaseId = lease.Id;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        db.AddRange(property, unit, lease,
            new Tariff(new DateOnly(2025, 7, 1), 50, 200, 300),
            new Tariff(new DateOnly(2026, 7, 1), 50, 225, 340),
            new MeterReading(unit.Id, new DateOnly(2026, 6, 16), 1000),
            new MeterReading(unit.Id, new DateOnly(2026, 7, 16), 1120));
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<BillingResult> Run()
    {
        var response = await _client.PostAsync("/api/v1/billing-runs", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BillingResult>())!;
    }

    private async Task<long> Balance()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        return await db.Set<JournalLine>()
            .Where(l => l.LeaseId == _leaseId && l.Account == Account.TenantReceivable)
            .SumAsync(l => l.AmountCents);
    }

    [Fact]
    public async Task Running_twice_charges_rent_and_electricity_once()
    {
        Assert.Equal(new BillingResult(1, 1), await Run());
        Assert.Equal(new BillingResult(0, 0), await Run());

        // Rent 150 000 plus the hand-worked electricity amount of 33 025.
        Assert.Equal(183_025, await Balance());
    }

    [Fact]
    public async Task Five_runs_at_once_charge_once()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Run()));

        Assert.Equal(1, results.Sum(r => r.RentCharges));
        Assert.Equal(1, results.Sum(r => r.ElectricityCharges));
        Assert.Equal(183_025, await Balance());
    }
}
