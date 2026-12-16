using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Statements;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Statements;

namespace YardLedger.Api.Statements;

public sealed record StatementLineResponse(
    DateOnly Date, string Description, long ChargeCents, long PaymentCents, long BalanceCents);

public sealed record StatementChargeResponse(
    DateOnly Date, string Description, long AmountCents, long PaidCents, long OutstandingCents);

public sealed record StatementResponse(
    DateOnly From, DateOnly To, long OpeningBalanceCents, StatementLineResponse[] Lines,
    long ClosingBalanceCents, StatementChargeResponse[] Charges, long CreditCents)
{
    public static StatementResponse Of(Statement s) => new(
        s.From, s.To, s.OpeningBalanceCents,
        s.Lines.Select(l => new StatementLineResponse(l.Date, l.Description, l.ChargeCents, l.PaymentCents, l.BalanceCents)).ToArray(),
        s.ClosingBalanceCents,
        s.Charges.Select(c => new StatementChargeResponse(c.Date, c.Description, c.AmountCents, c.PaidCents, c.OutstandingCents)).ToArray(),
        s.CreditCents);
}

public static class StatementEndpoints
{
    public static void MapStatementEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/leases/{leaseId:guid}/statement", GetStatement);
        api.MapGet("/leases/{leaseId:guid}/statement.pdf", GetStatementPdf);
    }

    private static async Task<Results<Ok<StatementResponse>, NotFound>> GetStatement(
        Guid leaseId, [FromQuery(Name = "from")] DateOnly? start, [FromQuery(Name = "to")] DateOnly? end,
        LedgerDbContext db, CancellationToken ct)
    {
        var loaded = await Load(leaseId, start, end, db, ct);
        return loaded is null ? TypedResults.NotFound() : TypedResults.Ok(StatementResponse.Of(loaded.Value.Statement));
    }

    private static async Task<Results<FileContentHttpResult, NotFound>> GetStatementPdf(
        Guid leaseId, [FromQuery(Name = "from")] DateOnly? start, [FromQuery(Name = "to")] DateOnly? end,
        LedgerDbContext db, CancellationToken ct)
    {
        var loaded = await Load(leaseId, start, end, db, ct);
        if (loaded is null)
            return TypedResults.NotFound();

        var pdf = StatementPdf.Render(loaded.Value.Statement, loaded.Value.Reference);
        return TypedResults.File(pdf, "application/pdf", "statement.pdf");
    }

    private static async Task<(string Reference, Statement Statement)?> Load(
        Guid leaseId, DateOnly? start, DateOnly? end, LedgerDbContext db, CancellationToken ct)
    {
        var from = start ?? throw new ArgumentException("from is required.");
        var to = end ?? throw new ArgumentException("to is required.");

        var reference = await db.Leases.AsNoTracking().Where(x => x.Id == leaseId)
            .Select(x => x.PaymentReference).SingleOrDefaultAsync(ct);
        if (reference is null)
            return null;

        return (reference, await new StatementReader(db).ReadAsync(leaseId, from, to, ct));
    }
}
