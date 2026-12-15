using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Rentals;
using YardLedger.Infrastructure;
using YardLedger.Infrastructure.Rentals;

namespace YardLedger.Api.Rentals;

public static class RentalEndpoints
{
    public static void MapRentalEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/properties", CreateProperty);
        api.MapGet("/properties/{propertyId:guid}", GetProperty);
        api.MapPost("/properties/{propertyId:guid}/units", CreateUnit);
        api.MapGet("/units/{unitId:guid}", GetUnit);
        api.MapPost("/units/{unitId:guid}/leases", CreateLease);
        api.MapGet("/leases/{leaseId:guid}", GetLease);
    }

    private static async Task<Created<PropertyResponse>> CreateProperty(
        CreatePropertyRequest request, LedgerDbContext db, CancellationToken ct)
    {
        var property = new Property(request.Name, request.Address);
        db.Properties.Add(property);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/v1/properties/{property.Id}", PropertyResponse.From(property));
    }

    private static async Task<Results<Ok<PropertyResponse>, NotFound>> GetProperty(
        Guid propertyId, LedgerDbContext db, CancellationToken ct)
    {
        var property = await db.Properties.AsNoTracking().SingleOrDefaultAsync(x => x.Id == propertyId, ct);
        return property is null ? TypedResults.NotFound() : TypedResults.Ok(PropertyResponse.From(property));
    }

    private static async Task<Results<Created<UnitResponse>, NotFound>> CreateUnit(
        Guid propertyId, CreateUnitRequest request, LedgerDbContext db, CancellationToken ct)
    {
        if (!await db.Properties.AnyAsync(x => x.Id == propertyId, ct))
            return TypedResults.NotFound();

        var unit = new Unit(propertyId, request.Label);
        db.Units.Add(unit);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/v1/units/{unit.Id}", UnitResponse.From(unit));
    }

    private static async Task<Results<Ok<UnitResponse>, NotFound>> GetUnit(
        Guid unitId, LedgerDbContext db, CancellationToken ct)
    {
        var unit = await db.Units.AsNoTracking().SingleOrDefaultAsync(x => x.Id == unitId, ct);
        return unit is null ? TypedResults.NotFound() : TypedResults.Ok(UnitResponse.From(unit));
    }

    private static async Task<Results<Created<LeaseResponse>, NotFound, ProblemHttpResult>> CreateLease(
        Guid unitId, CreateLeaseRequest request, LedgerDbContext db, CancellationToken ct)
    {
        if (!await db.Units.AnyAsync(x => x.Id == unitId, ct))
            return TypedResults.NotFound();

        var lease = new Lease(unitId,
            request.StartDate ?? throw new ArgumentException("startDate is required."),
            request.EndDate, request.RentCents, request.DepositCents, request.PaymentReference);

        if (!await new LeaseRegistration(db).AddAsync(lease, ct))
            return TypedResults.Problem(statusCode: 409, detail: "The unit already has a lease for those dates.");

        return TypedResults.Created($"/api/v1/leases/{lease.Id}", LeaseResponse.From(lease));
    }

    private static async Task<Results<Ok<LeaseResponse>, NotFound>> GetLease(
        Guid leaseId, LedgerDbContext db, CancellationToken ct)
    {
        var lease = await db.Leases.AsNoTracking().SingleOrDefaultAsync(x => x.Id == leaseId, ct);
        return lease is null ? TypedResults.NotFound() : TypedResults.Ok(LeaseResponse.From(lease));
    }
}
