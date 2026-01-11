using System;

namespace InvestorProfileService.Investors;

/// <summary>
/// Event published when investor status changes
/// </summary>
[Serializable]
public class InvestorStatusChangedEvent
{
    public Guid InvestorId { get; set; }
    public InvestorStatus OldStatus { get; set; }
    public InvestorStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
}
