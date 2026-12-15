using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Electricity;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Electricity;

namespace YardLedger.Api.Electricity;

public sealed record CreateTariffRequest(
    DateOnly? EffectiveFrom, decimal FirstBlockKwh, decimal FirstRateCents, decimal RestRateCents);

public sealed record TariffResponse(
    DateOnly EffectiveFrom, decimal FirstBlockKwh, decimal FirstRateCents, decimal RestRateCents)
{
    public static TariffResponse From(Tariff t) =>
        new(t.EffectiveFrom, t.FirstBlockKwh, t.FirstRateCents, t.RestRateCents);
}

public sealed record CreateReadingRequest(DateOnly? ReadOn, decimal? Kwh);

public sealed record ReadingResponse(Guid Id, Guid UnitId, DateOnly ReadOn, decimal Kwh)
{
    public static ReadingResponse From(MeterReading r) => new(r.Id, r.UnitId, r.ReadOn, r.Kwh);
}

public static class ElectricityEndpoints
{
    public static void MapElectricityEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/tariffs", CreateTariff);
        api.MapGet("/tariffs", GetTariffs);
        api.MapPost("/units/{unitId:guid}/readings", CreateReading);
        api.MapGet("/units/{unitId:guid}/readings", GetReadings);
    }

    private static async Task<Created<TariffResponse>> CreateTariff(
        CreateTariffRequest request, LedgerDbContext db, CancellationToken ct)
    {
        var tariff = new Tariff(
            request.EffectiveFrom ?? throw new ArgumentException("effectiveFrom is required."),
            request.FirstBlockKwh, request.FirstRateCents, request.RestRateCents);
        db.Tariffs.Add(tariff);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created("/api/v1/tariffs", TariffResponse.From(tariff));
    }

    private static async Task<Ok<TariffResponse[]>> GetTariffs(LedgerDbContext db, CancellationToken ct)
    {
        var tariffs = await db.Tariffs.AsNoTracking().OrderBy(x => x.EffectiveFrom).ToListAsync(ct);
        return TypedResults.Ok(tariffs.Select(TariffResponse.From).ToArray());
    }

    private static async Task<Results<Created<ReadingResponse>, NotFound, ProblemHttpResult>> CreateReading(
        Guid unitId, CreateReadingRequest request, LedgerDbContext db, CancellationToken ct)
    {
        if (!await db.Units.AnyAsync(x => x.Id == unitId, ct))
            return TypedResults.NotFound();

        var reading = new MeterReading(unitId,
            request.ReadOn ?? throw new ArgumentException("readOn is required."),
            request.Kwh ?? throw new ArgumentException("kwh is required."));

        if (!await new ReadingRegistration(db).AddAsync(reading, ct))
            return TypedResults.Problem(statusCode: 409,
                detail: "The reading does not fit between the earlier and later readings.");

        return TypedResults.Created($"/api/v1/units/{unitId}/readings", ReadingResponse.From(reading));
    }

    private static async Task<Results<Ok<ReadingResponse[]>, NotFound>> GetReadings(
        Guid unitId, LedgerDbContext db, CancellationToken ct)
    {
        if (!await db.Units.AnyAsync(x => x.Id == unitId, ct))
            return TypedResults.NotFound();

        var readings = await db.MeterReadings.AsNoTracking()
            .Where(x => x.UnitId == unitId).OrderBy(x => x.ReadOn).ToListAsync(ct);
        return TypedResults.Ok(readings.Select(ReadingResponse.From).ToArray());
    }
}
