namespace NotificationService.Api.Contracts;

public sealed record InvestorRegisteredIntegrationEvent
{
    public Guid InvestorId { get; init; }
    public Guid UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public DateTime OccurredAtUtc { get; init; }
    public string CorrelationId { get; init; } = string.Empty;
    public string ActionContext { get; init; } = "pending_review";
}
