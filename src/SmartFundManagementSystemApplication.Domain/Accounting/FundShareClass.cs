using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartFundManagementSystemApplication.Domain.Accounting
{
    public class FundShareClass : FullAuditedAggregateRoot<Guid>
    {
        public Guid FundId { get; set; }
        public virtual Fund Fund { get; set; } = null!;
        
        public string ClassCode { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string Currency { get; set; } = "VND";
        public decimal InitialNav { get; set; } = 10000m;
        public long OutstandingShares { get; set; }
        public DateTime EffectiveDate { get; set; }
        public bool IsActive { get; set; } = true;
        
        protected FundShareClass() { }
        
        public FundShareClass(
            Guid id,
            Guid fundId,
            string classCode,
            string className,
            long outstandingShares,
            DateTime effectiveDate)
            : base(id)
        {
            FundId = fundId;
            ClassCode = classCode;
            ClassName = className;
            OutstandingShares = outstandingShares;
            EffectiveDate = effectiveDate;
        }
    }
}
