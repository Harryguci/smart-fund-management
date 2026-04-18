using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartFundManagementSystemApplication.Domain.Accounting
{
    public class Liability : FullAuditedAggregateRoot<Guid>
    {
        public Guid FundId { get; set; }
        public virtual Fund Fund { get; set; } = null!;
        
        public string LiabilityType { get; set; } = string.Empty; // Fee, Tax, Payable, etc.
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "VND";
        public DateTime AccruedDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Accrued, Paid
        
        protected Liability() { }
        
        public Liability(
            Guid id,
            Guid fundId,
            string liabilityType,
            decimal amount,
            DateTime accruedDate)
            : base(id)
        {
            FundId = fundId;
            LiabilityType = liabilityType;
            Amount = amount;
            AccruedDate = accruedDate;
        }
    }
}
