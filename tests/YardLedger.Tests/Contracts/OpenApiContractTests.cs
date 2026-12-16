using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

namespace YardLedger.Tests.Contracts;

public class OpenApiContractTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Generated_openapi_matches_committed_contract()
    {
        using var client = factory.CreateClient();

        var generated = JsonNode.Parse(
            await client.GetStringAsync("/openapi/v1.json"));

        var contractPath = Path.Combine(
            AppContext.BaseDirectory, "openapi", "v1.json");

        var committed = JsonNode.Parse(
            await File.ReadAllTextAsync(contractPath));

        Assert.NotNull(committed);
        Assert.NotNull(generated);

        var expected = committed.AsObject();
        var actual = generated.AsObject();

        // Server addresses vary between deployment and test environments.
        expected.Remove("servers");
        actual.Remove("servers");

        var sections = expected.Select(section => section.Key)
            .Union(actual.Select(section => section.Key));

        var differences = sections
            .Where(section =>
                expected.ContainsKey(section) != actual.ContainsKey(section) ||
                !JsonNode.DeepEquals(expected[section], actual[section]))
            .ToArray();

        Assert.True(
            differences.Length == 0,
            $"OpenAPI contract differs in: {string.Join(", ", differences)}");
    }
}
