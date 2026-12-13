using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Imports;

namespace YardLedger.Tests.Imports;

public class BankImportTests : IAsyncLifetime
{
    private const string FirstFile = """
        date,description,amount
        2026-12-01,room 1 rent,1500.00
        2026-12-03,ROOM10 Dec,800.00
        2026-12-05,no reference,200.00
        2026-12-05,ROOM1 power,100.00
        2026-12-05,ROOM1 power,100.00
        """;

    private const string OverlappingFile = """
        date,description,amount
        2026-12-03,ROOM10 Dec,800.00
        2026-12-05,no reference,200.00
        2026-12-05,ROOM1 power,100.00
        2026-12-05,ROOM1 power,100.00
        2026-12-09,ROOM1,50.00
        """;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17.6").Build();
    private readonly Property _property = new("Test yard", "1 Test Street");
    private readonly Unit _unit1;
    private readonly Unit _unit10;
    private readonly Lease _room1;
    private readonly Lease _room10;

    public BankImportTests()
    {
        _unit1 = new Unit(_property.Id, "Room 1");
        _unit10 = new Unit(_property.Id, "Room 10");
        _room1 = new Lease(_unit1.Id, new DateOnly(2026, 1, 1), null, 150_000, 0, "ROOM1");
        _room10 = new Lease(_unit10.Id, new DateOnly(2026, 1, 1), null, 80_000, 0, "ROOM10");
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = CreateDb();
        await db.Database.MigrateAsync();
        db.AddRange(_property, _unit1, _unit10, _room1, _room10);
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    private LedgerDbContext CreateDb() => new(
        new DbContextOptionsBuilder<LedgerDbContext>().UseNpgsql(_postgres.GetConnectionString()).Options);

    private async Task<ImportResult> Import(string csv)
    {
        await using var db = CreateDb();
        return await new BankImporter(db).ImportAsync(csv);
    }

    private async Task<long> Balance(Lease lease)
    {
        await using var db = CreateDb();
        return await db.Set<JournalLine>()
            .Where(line => line.LeaseId == lease.Id && line.Account == Account.TenantReceivable)
            .SumAsync(line => line.AmountCents);
    }

    [Fact]
    public async Task Duplicate_and_overlapping_files_do_not_change_balances()
    {
        Assert.Equal(new ImportResult(4, 1, 0, 0), await Import(FirstFile));
        Assert.Equal(-170_000, await Balance(_room1));
        Assert.Equal(-80_000, await Balance(_room10));

        Assert.Equal(new ImportResult(0, 0, 5, 0), await Import(FirstFile));
        Assert.Equal(-170_000, await Balance(_room1));

        Assert.Equal(new ImportResult(1, 0, 4, 0), await Import(OverlappingFile));
        Assert.Equal(-175_000, await Balance(_room1));
        Assert.Equal(-80_000, await Balance(_room10));
    }

    [Fact]
    public async Task The_same_file_imported_five_times_at_once_is_saved_once()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Import(FirstFile)));

        Assert.Equal(5, results.Sum(result => result.Matched + result.ForReview));
        await using var db = CreateDb();
        Assert.Equal(5, await db.BankLines.CountAsync());
        Assert.Equal(4, await db.JournalEntries.CountAsync());
    }
}
