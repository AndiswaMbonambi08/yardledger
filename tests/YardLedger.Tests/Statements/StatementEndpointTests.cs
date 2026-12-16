using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YardLedger.Api.Payments;
using YardLedger.Api.Rentals;
using YardLedger.Api.Statements;
using YardLedger.Domain.Ledger;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Billing;

namespace YardLedger.Tests.Statements;

public class StatementEndpointTests : IAsyncLifetime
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

        var property = await (await _client.PostAsJsonAsync("/api/v1/properties",
            new CreatePropertyRequest("Test yard", "1 Test Street"))).Content.ReadFromJsonAsync<PropertyResponse>();
        var unit = await (await _client.PostAsJsonAsync($"/api/v1/properties/{property!.Id}/units",
            new CreateUnitRequest("Room 1"))).Content.ReadFromJsonAsync<UnitResponse>();
        var lease = await (await _client.PostAsJsonAsync($"/api/v1/units/{unit!.Id}/leases",
            new CreateLeaseRequest(new DateOnly(2026, 1, 1), null, 150_000, 0, "ROOM1")))
            .Content.ReadFromJsonAsync<LeaseResponse>();
        _leaseId = lease!.Id;

        // Rent for November and December, a bank payment of 2 000.00 and a cash payment of 100.00.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
            await new RentBilling(db).ChargeAsync(_leaseId, 2026, 11);
            await new RentBilling(db).ChargeAsync(_leaseId, 2026, 12);
        }

        (await _client.PostAsync("/api/v1/bank-imports", new StringContent(
            "date,description,amount\n2026-12-05,ROOM1 payment,2000.00", Encoding.UTF8, "text/csv")))
            .EnsureSuccessStatusCode();

        var cash = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/leases/{_leaseId}/cash-payments")
        {
            Content = JsonContent.Create(new CashPaymentRequest(new DateOnly(2026, 12, 6), 10_000))
        };
        cash.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        (await _client.SendAsync(cash)).EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Statement_balance_equals_the_sum_of_the_ledger_entries()
    {
        var statement = await _client.GetFromJsonAsync<StatementResponse>(
            $"/api/v1/leases/{_leaseId}/statement?from=2026-12-01&to=2026-12-31");

        // Charged 300 000, paid 210 000, so 90 000 is owed.
        Assert.Equal(150_000, statement!.OpeningBalanceCents);
        Assert.Equal(3, statement.Lines.Length);
        Assert.Equal(90_000, statement.ClosingBalanceCents);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        var ledgerTotal = await db.Set<JournalLine>()
            .Where(l => l.LeaseId == _leaseId && l.Account == Account.TenantReceivable)
            .SumAsync(l => l.AmountCents);
        Assert.Equal(ledgerTotal, statement.ClosingBalanceCents);

        // The oldest charge is paid first, so only December is still owing.
        var december = Assert.Single(statement.Charges);
        Assert.Equal(60_000, december.PaidCents);
        Assert.Equal(90_000, december.OutstandingCents);
        Assert.Equal(statement.ClosingBalanceCents, statement.Charges.Sum(c => c.OutstandingCents) - statement.CreditCents);
    }

    [Fact]
    public async Task Statement_is_available_as_a_pdf()
    {
        var response = await _client.GetAsync($"/api/v1/leases/{_leaseId}/statement.pdf?from=2026-12-01&to=2026-12-31");
        var bytes = await response.Content.ReadAsByteArrayAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes));
        Assert.Contains("%%EOF", Encoding.ASCII.GetString(bytes));
    }

    [Fact]
    public async Task End_date_before_start_date_returns_400()
    {
        var response = await _client.GetAsync($"/api/v1/leases/{_leaseId}/statement?from=2026-12-31&to=2026-12-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Statement_for_an_unknown_lease_returns_404()
    {
        var response = await _client.GetAsync($"/api/v1/leases/{Guid.NewGuid()}/statement?from=2026-12-01&to=2026-12-31");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
