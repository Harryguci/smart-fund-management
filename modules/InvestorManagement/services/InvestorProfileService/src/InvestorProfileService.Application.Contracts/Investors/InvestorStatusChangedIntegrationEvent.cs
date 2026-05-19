using System;
using Volo.Abp.EventBus;

namespace InvestorProfileService.Investors;

[EventName("investor.status.changed")]
public sealed class InvestorStatusChangedIntegrationEvent
{
    public Guid InvestorId { get; set; }
    public Guid UserId { get; set; }
    public string OldStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}
