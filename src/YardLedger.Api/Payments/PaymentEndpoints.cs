using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Imports;
using YardLedger.Infrastructure.Payments;

namespace YardLedger.Api.Payments;

public sealed record ReviewLineResponse(Guid Id, DateOnly Date, string Description, long AmountCents);

public sealed record AssignBankLineRequest(Guid? LeaseId);

public sealed record CashPaymentRequest(DateOnly? Date, long AmountCents);

public sealed record CashPaymentResponse(Guid Id, Guid LeaseId, DateOnly Date, long AmountCents);

public static class PaymentEndpoints
{
    private const long MaxFileBytes = 1_000_000;

    public static void MapPaymentEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/bank-imports", ImportBankFile);
        api.MapGet("/bank-lines/review", GetReviewQueue);
        api.MapPost("/bank-lines/{bankLineId:guid}/assignment", AssignBankLine);
        api.MapPost("/leases/{leaseId:guid}/cash-payments", RecordCashPayment);
    }

    // The body is the CSV text itself, sent as text/csv.
    private static async Task<Ok<ImportResult>> ImportBankFile(
        HttpRequest request, LedgerDbContext db, CancellationToken ct)
    {
        if (request.ContentLength > MaxFileBytes)
            throw new ArgumentException("The file is larger than 1 MB.");

        using var reader = new StreamReader(request.Body);
        var csv = await reader.ReadToEndAsync(ct);
        return TypedResults.Ok(await new BankImporter(db).ImportAsync(csv, ct));
    }

    private static async Task<Ok<ReviewLineResponse[]>> GetReviewQueue(LedgerDbContext db, CancellationToken ct)
    {
        var lines = await db.BankLines.AsNoTracking()
            .Where(x => x.LeaseId == null).OrderBy(x => x.Date).ToListAsync(ct);
        return TypedResults.Ok(lines
            .Select(x => new ReviewLineResponse(x.Id, x.Date, x.Description, x.AmountCents)).ToArray());
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> AssignBankLine(
        Guid bankLineId, AssignBankLineRequest request, LedgerDbContext db, CancellationToken ct)
    {
        var leaseId = request.LeaseId ?? throw new ArgumentException("leaseId is required.");

        return await new PaymentPosting(db).AssignAsync(bankLineId, leaseId, ct) switch
        {
            AssignResult.Assigned => TypedResults.NoContent(),
            AssignResult.BankLineNotFound => TypedResults.NotFound(),
            AssignResult.LeaseNotFound => TypedResults.Problem(statusCode: 404, detail: "The lease does not exist."),
            _ => TypedResults.Problem(statusCode: 409, detail: "That bank line has already been assigned.")
        };
    }

    private static async Task<Results<Created<CashPaymentResponse>, Ok<CashPaymentResponse>, NotFound, ProblemHttpResult>>
        RecordCashPayment(
            Guid leaseId, CashPaymentRequest request,
            [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey,
            LedgerDbContext db, CancellationToken ct)
    {
        var key = idempotencyKey ?? throw new ArgumentException("The Idempotency-Key header is required.");
        var date = request.Date ?? throw new ArgumentException("date is required.");

        if (!await db.Leases.AnyAsync(x => x.Id == leaseId, ct))
            return TypedResults.NotFound();

        var response = new CashPaymentResponse(key, leaseId, date, request.AmountCents);
        return await new PaymentPosting(db).RecordCashAsync(key, leaseId, date, request.AmountCents, ct) switch
        {
            CashResult.Recorded => TypedResults.Created($"/api/v1/leases/{leaseId}", response),
            CashResult.AlreadyRecorded => TypedResults.Ok(response),
            _ => TypedResults.Problem(statusCode: 409, detail: "That Idempotency-Key was used for a different payment.")
        };
    }
}
