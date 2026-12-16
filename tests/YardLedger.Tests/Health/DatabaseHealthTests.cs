using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace YardLedger.Tests.Health;

public class DatabaseHealthTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Readiness_returns_ok_when_database_is_available()
    {
        var connection = await TestDatabase.NewConnectionStringAsync();

        await using var app = factory.WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:YardLedger", connection);
            host.UseSetting("Database:MigrateOnStartup", "false");
            host.UseSetting("Billing:RunInBackground", "false");
        });

        using var client = app.CreateClient();
        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Readiness_fails_but_liveness_passes_when_database_is_unavailable()
    {
        var connection = new NpgsqlConnectionStringBuilder(
            await TestDatabase.NewConnectionStringAsync())
        {
            Database = $"missing_{Guid.NewGuid():N}"
        }.ConnectionString;

        await using var app = factory.WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:YardLedger", connection);
            host.UseSetting("Database:MigrateOnStartup", "false");
            host.UseSetting("Billing:RunInBackground", "false");
        });

        using var client = app.CreateClient();

        var readiness = await client.GetAsync("/health/ready");
        var liveness = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, readiness.StatusCode);
        Assert.Equal("Unhealthy", await readiness.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, liveness.StatusCode);
    }
}
