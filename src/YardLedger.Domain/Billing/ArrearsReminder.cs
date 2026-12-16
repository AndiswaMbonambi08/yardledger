namespace YardLedger.Domain.Billing;

public sealed record ArrearsReminder(
    Guid LeaseId, DateOnly Month, DateOnly QueuedOn);
