using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YardLedger.Api.Billing;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;

namespace YardLedger.Tests.Billing;

public class ArrearsReminderTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Reminders_are_private_and_queued_once_per_lease_per_month()
    {
        var connection = await TestDatabase.NewConnectionStringAsync();

        // 22:30 UTC on 1 July is 00:30 on 2 July in South Africa.
        var clock = new FixedClock(
            new DateTimeOffset(2026, 7, 1, 22, 30, 0, TimeSpan.Zero));

        await using var app = CreateApp(connection, clock, false);
        using var client = app.CreateClient();

        client.DefaultRequestHeaders.Add("X-Api-Key", TestApiKey.Value);

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();

        var property = new Property("Test yard", "1 Test Street");
        db.Properties.Add(property);

        Lease CreateLease(int number)
        {
            var unit = new Unit(property.Id, $"Room {number}");
            var lease = new Lease(unit.Id,
                new DateOnly(2026, 1, 1), null,
                150_000, 0, $"ROOM{number}");

            db.Units.Add(unit);
            db.Leases.Add(lease);
            return lease;
        }

        var overdue = CreateLease(1);
        var paid = CreateLease(2);
        var today = CreateLease(3);
        var future = CreateLease(4);

        void Charge(Lease lease, DateOnly date)
        {
            db.JournalEntries.Add(JournalEntry.Post(date, "Rent",
                new JournalLine(Account.TenantReceivable, 150_000, lease.Id),
                new JournalLine(Account.RentIncome, -150_000)));
        }

        Charge(overdue, new DateOnly(2026, 7, 1));
        Charge(paid, new DateOnly(2026, 7, 1));
        Charge(today, new DateOnly(2026, 7, 2));
        Charge(future, new DateOnly(2026, 7, 3));

        db.JournalEntries.Add(JournalEntry.Post(
            new DateOnly(2026, 7, 2), "Cash payment",
            new JournalLine(Account.Cash, 150_000),
            new JournalLine(Account.TenantReceivable, -150_000, paid.Id)));

        await db.SaveChangesAsync();

        var ledgerCount = await db.JournalEntries.CountAsync();

        var runs = await Task.WhenAll(
            client.PostAsync("/api/v1/arrears-reminder-runs", null),
            client.PostAsync("/api/v1/arrears-reminder-runs", null));

        var queued = 0;

        foreach (var run in runs)
        {
            run.EnsureSuccessStatusCode();

            var result = await run.Content
                .ReadFromJsonAsync<ArrearsReminderRunResponse>();

            queued += result!.Queued;
        }

        Assert.Equal(1, queued);

        var json = await client.GetStringAsync("/api/v1/arrears-reminders");

        using var document = JsonDocument.Parse(json);
        var reminder = Assert.Single(document.RootElement.EnumerateArray());

        Assert.Equal(3, reminder.EnumerateObject().Count());
        Assert.Equal(overdue.Id, reminder.GetProperty("leaseId").GetGuid());
        Assert.Equal("2026-07-01", reminder.GetProperty("month").GetString());
        Assert.Equal("2026-07-02", reminder.GetProperty("queuedOn").GetString());

        Assert.Equal(ledgerCount, await db.JournalEntries.CountAsync());

        // A new month permits another reminder. Enable the actual worker.
        var nextMonth = new FixedClock(
            new DateTimeOffset(2026, 8, 1, 22, 30, 0, TimeSpan.Zero));

        await using var backgroundApp =
            CreateApp(connection, nextMonth, true);

        using var backgroundClient = backgroundApp.CreateClient();

        backgroundClient.DefaultRequestHeaders.Add(
            "X-Api-Key", TestApiKey.Value);

        var found = false;

        for (var attempt = 0; attempt < 50; attempt++)
        {
            var reminders = await backgroundClient
                .GetFromJsonAsync<ArrearsReminderResponse[]>(
                    "/api/v1/arrears-reminders");

            found = reminders!.Any(r =>
                r.LeaseId == overdue.Id &&
                r.Month == new DateOnly(2026, 8, 1));

            if (found)
                break;

            await Task.Delay(200);
        }

        Assert.True(found, "The background worker did not queue a reminder.");
    }

    private WebApplicationFactory<Program> CreateApp(
        string connection, TimeProvider clock, bool background) =>
        factory.WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:YardLedger", connection);
            host.UseSetting("Database:MigrateOnStartup", "false");
            host.UseSetting("Billing:RunInBackground", "false");
            host.UseSetting("Arrears:RunInBackground", background.ToString());
            host.UseSetting("Security:ApiKey", TestApiKey.Value);
            host.ConfigureServices(services =>
                services.AddSingleton<TimeProvider>(clock));
        });

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
