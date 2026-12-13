using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using YardLedger.Api.Rentals;

namespace YardLedger.Tests.Rentals;

public class RentalEndpointTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17.6").Build();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:YardLedger", _postgres.GetConnectionString());
            host.UseSetting("Database:MigrateOnStartup", "true");
        });
        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task<Guid> CreateUnit()
    {
        var property = await (await _client.PostAsJsonAsync("/api/v1/properties",
            new CreatePropertyRequest("Test yard", "1 Test Street"))).Content.ReadFromJsonAsync<PropertyResponse>();
        var unit = await (await _client.PostAsJsonAsync($"/api/v1/properties/{property!.Id}/units",
            new CreateUnitRequest("Room 1"))).Content.ReadFromJsonAsync<UnitResponse>();
        return unit!.Id;
    }

    private Task<HttpResponseMessage> CreateLease(Guid unitId, long rentCents, string reference) =>
        _client.PostAsJsonAsync($"/api/v1/units/{unitId}/leases",
            new CreateLeaseRequest(new DateOnly(2026, 1, 1), null, rentCents, 0, reference));

    [Fact]
    public async Task Negative_rent_returns_400_problem_json()
    {
        var response = await CreateLease(await CreateUnit(), -1, "ROOM1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("correlationId", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Two_overlapping_leases_at_once_create_only_one()
    {
        var unitId = await CreateUnit();

        var responses = await Task.WhenAll(
            CreateLease(unitId, 150_000, "ROOM1"),
            CreateLease(unitId, 150_000, "ROOM2"));

        Assert.Equal(
            new[] { HttpStatusCode.Created, HttpStatusCode.Conflict },
            responses.Select(r => r.StatusCode).Order());
    }

    [Fact]
    public async Task Unit_on_an_unknown_property_returns_404()
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/v1/properties/{Guid.NewGuid()}/units", new CreateUnitRequest("Room 1"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
