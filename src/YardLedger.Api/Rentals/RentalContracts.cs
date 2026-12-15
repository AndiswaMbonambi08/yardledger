using YardLedger.Domain.Rentals;

namespace YardLedger.Api.Rentals;

public sealed record CreatePropertyRequest(string Name, string Address);

public sealed record CreateUnitRequest(string Label);

public sealed record CreateLeaseRequest(
    DateOnly? StartDate, DateOnly? EndDate, long RentCents, long DepositCents, string PaymentReference);

public sealed record PropertyResponse(Guid Id, string Name, string Address)
{
    public static PropertyResponse From(Property p) => new(p.Id, p.Name, p.Address);
}

public sealed record UnitResponse(Guid Id, Guid PropertyId, string Label)
{
    public static UnitResponse From(Unit u) => new(u.Id, u.PropertyId, u.Label);
}

public sealed record LeaseResponse(
    Guid Id, Guid UnitId, DateOnly StartDate, DateOnly? EndDate,
    long RentCents, long DepositCents, string PaymentReference)
{
    public static LeaseResponse From(Lease l) =>
        new(l.Id, l.UnitId, l.StartDate, l.EndDate, l.RentCents, l.DepositCents, l.PaymentReference);
}
