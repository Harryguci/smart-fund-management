using System;
using Volo.Abp.EventBus;

namespace InvestorProfileService.Investors;

[EventName("investor.registered")]
public sealed class InvestorRegisteredIntegrationEvent
{
    public Guid InvestorId { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string ActionContext { get; set; } = "pending_review";
}
