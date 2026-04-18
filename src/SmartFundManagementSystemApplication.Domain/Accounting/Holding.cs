using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartFundManagementSystemApplication.Domain.Accounting
{
    public class Holding : FullAuditedAggregateRoot<Guid>
    {
        public Guid FundId { get; set; }
        public virtual Fund Fund { get; set; } = null!;
        
        public string SecuritySymbol { get; set; } = string.Empty;
        public string SecurityType { get; set; } = string.Empty; // Stock, Bond, Cash, etc.
        public decimal Quantity { get; set; }
        public decimal? CostBasis { get; set; }
        public DateTime HoldingDate { get; set; }
        
        protected Holding() { }
        
        public Holding(
            Guid id,
            Guid fundId,
            string securitySymbol,
            string securityType,
            decimal quantity,
            DateTime holdingDate)
            : base(id)
        {
            FundId = fundId;
            SecuritySymbol = securitySymbol;
            SecurityType = securityType;
            Quantity = quantity;
            HoldingDate = holdingDate;
        }
    }
}
