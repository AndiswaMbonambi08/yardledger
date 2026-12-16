using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace YardLedger.Tests.Security;

public class ApiKeyTests
{
    [Theory]
    [InlineData("GET", "/api/v1/bank-lines/review")]
    [InlineData("POST", "/api/v1/billing-runs")]
    public async Task Missing_key_returns_unauthorized(string method, string path)
    {
        using var factory = CreateFactory(TestApiKey.Value);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Incorrect_key_returns_unauthorized()
    {
        using var factory = CreateFactory(TestApiKey.Value);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", new string('b', 64));

        var response = await client.GetAsync("/api/v1/bank-lines/review");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Missing_server_key_does_not_allow_access()
    {
        using var factory = CreateFactory(string.Empty);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey.Value);

        var response = await client.GetAsync("/api/v1/bank-lines/review");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory(string key) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("Security:ApiKey", key);
            host.UseSetting("Database:MigrateOnStartup", "false");
            host.UseSetting("Billing:RunInBackground", "false");
        });
}
