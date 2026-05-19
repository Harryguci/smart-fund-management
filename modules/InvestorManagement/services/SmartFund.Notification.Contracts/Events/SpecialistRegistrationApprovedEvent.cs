namespace SmartFund.Notification.Contracts.Events;

public sealed class SpecialistRegistrationApprovedEvent
{
    public Guid RequestId { get; init; }
    public Guid UserId { get; init; }
    public string? Email { get; init; }
    public DateTime OccurredAtUtc { get; init; }
}
