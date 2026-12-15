using Npgsql;
using Testcontainers.PostgreSql;

namespace YardLedger.Tests;

// One container for the whole test run. Each test gets its own empty database.
public static class TestDatabase
{
    private static readonly Lazy<Task<PostgreSqlContainer>> Postgres = new(async () =>
    {
        var container = new PostgreSqlBuilder("postgres:17.6").Build();
        await container.StartAsync();
        return container;
    });

    public static async Task<string> NewConnectionStringAsync()
    {
        var container = await Postgres.Value;
        return new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}"
        }.ConnectionString;
    }
}
