using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Billing;

namespace YardLedger.Tests.Billing;

public class RentBillingTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17.6").Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = CreateDb();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private LedgerDbContext CreateDb() => new(
        new DbContextOptionsBuilder<LedgerDbContext>().UseNpgsql(_postgres.GetConnectionString()).Options);

    [Fact]
    public async Task Ten_runs_at_once_charge_the_month_once()
    {
        var property = new Property("Test yard", "1 Test Street");
        var unit = new Unit(property.Id, "Room 1");
        var lease = new Lease(unit.Id, new DateOnly(2026, 1, 1), null, 150_000, 150_000, "ROOM1");
        await using var db = CreateDb();
        db.AddRange(property, unit, lease);
        await db.SaveChangesAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
        {
            await using var run = CreateDb();
            return await new RentBilling(run).ChargeAsync(lease.Id, 2026, 12);
        }));

        Assert.Equal(1, results.Count(charged => charged));
        Assert.Equal(1, await db.BillingCharges.CountAsync());
        Assert.Equal(1, await db.JournalEntries.CountAsync());
    }
}
