namespace NotificationService.Api.Contracts;

public sealed class SpecialistRegistrationApprovedIntegrationEvent
{
    public Guid RequestId { get; init; }
    public Guid UserId { get; init; }
    public string? Email { get; init; }
    public DateTime OccurredAtUtc { get; init; }
}
