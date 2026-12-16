using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YardLedger.Api.Rentals;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;

namespace YardLedger.Tests.Rentals;

public class DepositSettlementEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Settlement_itemises_deductions_without_changing_the_ledger()
    {
        var connection = await TestDatabase.NewConnectionStringAsync();

        await using var app = factory.WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:YardLedger", connection);
            host.UseSetting("Database:MigrateOnStartup", "false");
            host.UseSetting("Billing:RunInBackground", "false");
            host.UseSetting("Security:ApiKey", TestApiKey.Value);
        });

        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey.Value);

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();

        var property = new Property("Test yard", "1 Test Street");
        var unit = new Unit(property.Id, "Room 1");

        var ended = new Lease(unit.Id,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 28),
            150_000, 150_000, "ROOM1");

        var active = new Lease(unit.Id,
            new DateOnly(2026, 3, 1), null,
            150_000, 150_000, "ROOM2");

        db.Properties.Add(property);
        db.Units.Add(unit);
        db.Leases.AddRange(ended, active);

        db.JournalEntries.AddRange(
            JournalEntry.Post(new DateOnly(2026, 2, 1), "February rent",
                new JournalLine(Account.TenantReceivable, 150_000, ended.Id),
                new JournalLine(Account.RentIncome, -150_000)),
            JournalEntry.Post(new DateOnly(2026, 2, 10), "Cash payment",
                new JournalLine(Account.Cash, 110_000),
                new JournalLine(Account.TenantReceivable, -110_000, ended.Id)));

        await db.SaveChangesAsync();

        var before = await db.JournalEntries.CountAsync();

        var request = new DepositSettlementRequest(
            150_000, [new DepositDeductionRequest("Repairs", 20_000)]);

        var uri = $"/api/v1/leases/{ended.Id}/deposit-settlement";

        var response = await client.PostAsJsonAsync(uri, request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DepositSettlementResponse>();

        Assert.NotNull(result);

        // R400 unpaid rent and R200 repairs.
        // R1 500 deposit minus R600 deductions = R900 refund.
        Assert.Equal(2, result.Deductions.Length);
        Assert.Equal(40_000, result.Deductions[0].AmountCents);
        Assert.Equal(20_000, result.Deductions[1].AmountCents);
        Assert.Equal(60_000, result.TotalDeductionsCents);
        Assert.Equal(90_000, result.RefundCents);
        Assert.Equal(0, result.RemainingDueCents);

        var repeated = await client.PostAsJsonAsync(uri, request);
        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(before, await db.JournalEntries.CountAsync());

        var activeResponse = await client.PostAsJsonAsync(
            $"/api/v1/leases/{active.Id}/deposit-settlement", request);

        Assert.Equal(HttpStatusCode.Conflict, activeResponse.StatusCode);

        var invalidResponse = await client.PostAsJsonAsync(uri,
            new DepositSettlementRequest(
                150_000, [new DepositDeductionRequest("Repairs", -100)]));

        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
    }
}
