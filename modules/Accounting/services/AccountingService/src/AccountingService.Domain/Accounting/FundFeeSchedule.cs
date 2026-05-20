using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace AccountingService.Domain.Accounting;

public class FundFeeSchedule : FullAuditedAggregateRoot<Guid>
{
    public string FundCode { get; set; } = string.Empty;
    public Guid? FundId { get; set; }
    public decimal ManagementFeeRateAnnual { get; set; } = 0.0175m;
    public decimal CustodianFeeRateAnnual { get; set; } = 0.0008m;
    public decimal AdminFeeRateAnnual { get; set; }
    public decimal AuditorFeeRateAnnual { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public bool IsActive { get; set; } = true;

    protected FundFeeSchedule() { }

    public FundFeeSchedule(Guid id, string fundCode, DateTime effectiveFrom)
        : base(id)
    {
        FundCode = fundCode;
        EffectiveFrom = effectiveFrom;
    }
}
