using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YardLedger.Api.Payments;
using YardLedger.Api.Rentals;
using YardLedger.Domain.Ledger;
using YardLedger.Infrastructure;

namespace YardLedger.Tests.Payments;

public class PaymentEndpointTests : IAsyncLifetime
{
    private const string Csv = """
        date,description,amount
        2026-12-01,room 1 rent,1500.00
        2026-12-05,no reference,200.00
        """;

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
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task Upload(string csv)
    {
        var response = await _client.PostAsync("/api/v1/bank-imports", new StringContent(csv, Encoding.UTF8, "text/csv"));
        response.EnsureSuccessStatusCode();
    }

    private async Task<ReviewLineResponse[]> ReviewQueue() =>
        (await _client.GetFromJsonAsync<ReviewLineResponse[]>("/api/v1/bank-lines/review"))!;

    private Task<HttpResponseMessage> Cash(Guid? key, long cents)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/leases/{_leaseId}/cash-payments")
        {
            Content = JsonContent.Create(new CashPaymentRequest(new DateOnly(2026, 12, 5), cents))
        };
        if (key is not null)
            request.Headers.Add("Idempotency-Key", key.Value.ToString());
        return _client.SendAsync(request);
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
    public async Task Unclear_payment_waits_in_the_review_queue()
    {
        await Upload(Csv);

        var queue = await ReviewQueue();

        Assert.Equal(20_000, Assert.Single(queue).AmountCents);
        Assert.Equal(-150_000, await Balance());
    }

    [Fact]
    public async Task Assigning_a_review_line_twice_at_once_posts_it_once()
    {
        await Upload(Csv);
        var lineId = (await ReviewQueue()).Single().Id;

        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ =>
            _client.PostAsJsonAsync($"/api/v1/bank-lines/{lineId}/assignment", new AssignBankLineRequest(_leaseId))));

        Assert.Equal(
            new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict },
            responses.Select(r => r.StatusCode).Order());
        Assert.Empty(await ReviewQueue());
        Assert.Equal(-170_000, await Balance());
    }

    [Fact]
    public async Task Cash_payment_sent_twice_with_the_same_key_is_recorded_once()
    {
        var key = Guid.NewGuid();

        var first = await Cash(key, 5_000);
        var second = await Cash(key, 5_000);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(-5_000, await Balance());
    }

    [Fact]
    public async Task Cash_payment_without_a_key_returns_400()
    {
        var response = await Cash(null, 5_000);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Malformed_bank_file_returns_400()
    {
        var response = await _client.PostAsync("/api/v1/bank-imports", new StringContent("nonsense", Encoding.UTF8, "text/csv"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
