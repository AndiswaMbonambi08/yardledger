using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using YardLedger.Infrastructure;

namespace YardLedger.Tests;

// One container for the whole run. The schema is migrated once into a template,
// and each test gets a quick copy of it instead of running every migration again.
public static class TestDatabase
{
    private const string TemplateName = "yardledger_template";

    private static readonly Lazy<Task<PostgreSqlContainer>> Postgres = new(async () =>
    {
        var container = new PostgreSqlBuilder("postgres:17.6").Build();
        await container.StartAsync();
        return container;
    });

    private static readonly Lazy<Task> Template = new(CreateTemplateAsync);

    public static async Task<string> NewConnectionStringAsync()
    {
        var container = await Postgres.Value;
        await Template.Value;

        var name = $"test_{Guid.NewGuid():N}";
        await using var admin = new NpgsqlConnection(ConnectionString(container, "postgres"));
        await admin.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name} TEMPLATE {TemplateName}", admin);
        await command.ExecuteNonQueryAsync();

        return ConnectionString(container, name);
    }

    private static async Task CreateTemplateAsync()
    {
        var container = await Postgres.Value;
        var options = new DbContextOptionsBuilder<LedgerDbContext>()
            .UseNpgsql(ConnectionString(container, TemplateName)).Options;

        await using (var db = new LedgerDbContext(options))
            await db.Database.MigrateAsync();

        // A template cannot be copied while anything is connected to it.
        NpgsqlConnection.ClearAllPools();
    }

    private static string ConnectionString(PostgreSqlContainer container, string database) =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = database }.ConnectionString;
}
