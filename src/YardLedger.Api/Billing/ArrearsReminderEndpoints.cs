using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Billing;

namespace YardLedger.Api.Billing;

public sealed record ArrearsReminderResponse(
    Guid LeaseId, DateOnly Month, DateOnly QueuedOn);

public sealed record ArrearsReminderRunResponse(int Queued);

public static class ArrearsReminderEndpoints
{
    public static void MapArrearsReminderEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/arrears-reminders", GetReminders);
        api.MapPost("/arrears-reminder-runs", RunReminders);
    }

    private static async Task<Ok<ArrearsReminderResponse[]>> GetReminders(
        LedgerDbContext db, CancellationToken ct)
    {
        var reminders = await db.ArrearsReminders.AsNoTracking()
            .OrderBy(x => x.Month).ThenBy(x => x.LeaseId)
            .Select(x => new ArrearsReminderResponse(
                x.LeaseId, x.Month, x.QueuedOn))
            .ToArrayAsync(ct);

        return TypedResults.Ok(reminders);
    }

    private static async Task<Ok<ArrearsReminderRunResponse>> RunReminders(
        ArrearsReminderRun run, CancellationToken ct)
    {
        return TypedResults.Ok(
            new ArrearsReminderRunResponse(await run.RunAsync(ct)));
    }
}
