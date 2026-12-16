using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using YardLedger.Api.Electricity;
using YardLedger.Api.Rentals;

namespace YardLedger.Tests.Electricity;

public class ElectricityEndpointTests : IAsyncLifetime
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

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
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private async Task<Guid> CreateUnit()
    {
        var property = await (await _client.PostAsJsonAsync("/api/v1/properties",
            new CreatePropertyRequest("Test yard", "1 Test Street"))).Content.ReadFromJsonAsync<PropertyResponse>();
        var unit = await (await _client.PostAsJsonAsync($"/api/v1/properties/{property!.Id}/units",
            new CreateUnitRequest("Room 1"))).Content.ReadFromJsonAsync<UnitResponse>();
        return unit!.Id;
    }

    private Task<HttpResponseMessage> CreateTariff(decimal restRateCents) =>
        _client.PostAsJsonAsync("/api/v1/tariffs",
            new CreateTariffRequest(new DateOnly(2026, 7, 1), 50, 225, restRateCents));

    private Task<HttpResponseMessage> CreateReading(Guid unitId, int month, decimal kwh) =>
        _client.PostAsJsonAsync($"/api/v1/units/{unitId}/readings",
            new CreateReadingRequest(new DateOnly(2026, month, 1), kwh));

    [Fact]
    public async Task Tariff_with_a_cheaper_second_block_returns_400()
    {
        var response = await CreateTariff(100);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Second_tariff_on_the_same_date_returns_409()
    {
        await CreateTariff(340);

        var response = await CreateTariff(350);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Reading_lower_than_an_earlier_one_returns_409()
    {
        var unitId = await CreateUnit();
        Assert.Equal(HttpStatusCode.Created, (await CreateReading(unitId, 10, 500)).StatusCode);

        var response = await CreateReading(unitId, 11, 400);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Reading_for_an_unknown_unit_returns_404()
    {
        var response = await CreateReading(Guid.NewGuid(), 10, 500);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
