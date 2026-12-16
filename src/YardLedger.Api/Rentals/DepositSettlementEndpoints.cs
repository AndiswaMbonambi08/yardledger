using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Statements;

namespace YardLedger.Api.Rentals;

public sealed record DepositDeductionRequest(
    string Description, long AmountCents);

public sealed record DepositSettlementRequest(
    long? DepositHeldCents, DepositDeductionRequest[]? Deductions);

public sealed record DepositDeductionResponse(
    string Source, string Description, long AmountCents);

public sealed record DepositSettlementResponse(
    Guid LeaseId,
    DateOnly EndDate,
    DateOnly AsOf,
    long AgreedDepositCents,
    long DepositHeldCents,
    DepositDeductionResponse[] Deductions,
    long TotalDeductionsCents,
    long RefundCents,
    long RemainingDueCents,
    long LedgerCreditCents);

public static class DepositSettlementEndpoints
{
    public static void MapDepositSettlementEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/leases/{leaseId:guid}/deposit-settlement", Calculate);
    }

    private static async Task<Results<Ok<DepositSettlementResponse>, NotFound, ProblemHttpResult>> Calculate(
        Guid leaseId,
        DepositSettlementRequest request,
        LedgerDbContext db,
        TimeProvider clock,
        CancellationToken ct)
    {
        var lease = await db.Leases.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == leaseId, ct);

        if (lease is null)
            return TypedResults.NotFound();

        var zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg");
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);

        if (lease.EndDate is not DateOnly endDate || endDate > today)
            return TypedResults.Problem(
                statusCode: 409,
                detail: "The lease has not reached its end date.");

        var held = request.DepositHeldCents
            ?? throw new ArgumentException("depositHeldCents is required.");

        if (held < 0 || held > lease.DepositCents)
            throw new ArgumentException(
                "The deposit held must be between zero and the agreed deposit.");

        var deductions = new List<DepositDeductionResponse>();

        var statement = await new StatementReader(db)
            .ReadAsync(leaseId, lease.StartDate, today, ct);

        foreach (var charge in statement.Charges.Where(c => c.OutstandingCents > 0))
        {
            deductions.Add(new DepositDeductionResponse(
                "ledger", charge.Description, charge.OutstandingCents));
        }

        foreach (var item in request.Deductions ?? [])
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Description))
                throw new ArgumentException("A deduction needs a description.");

            if (item.Description.Length > 200)
                throw new ArgumentException("A deduction description is too long.");

            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(item.AmountCents);

            deductions.Add(new DepositDeductionResponse(
                "manual", item.Description.Trim(), item.AmountCents));
        }

        var settlement = DepositSettlement.Calculate(
            held, deductions.Select(d => d.AmountCents));

        return TypedResults.Ok(new DepositSettlementResponse(
            leaseId, endDate, today, lease.DepositCents,
            held, deductions.ToArray(), settlement.TotalDeductionsCents,
            settlement.RefundCents, settlement.RemainingDueCents,
            statement.CreditCents));
    }
}
