using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartFundManagementSystemApplication.Domain.Accounting
{
    public class NavCalculation : FullAuditedAggregateRoot<Guid>
    {
        public Guid FundId { get; set; }
        public virtual Fund Fund { get; set; } = null!;
        
        public DateTime CalculationDate { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Completed, Failed
        public decimal TotalAssets { get; set; }
        public decimal TotalLiabilities { get; set; }
        public long OutstandingShares { get; set; }
        public decimal NavPerShare { get; set; }
        public DateTime CalculatedAt { get; set; }
        public string? DetailsJson { get; set; } // JSON breakdown
        
        protected NavCalculation() { }
        
        public NavCalculation(
            Guid id,
            Guid fundId,
            DateTime calculationDate)
            : base(id)
        {
            FundId = fundId;
            CalculationDate = calculationDate;
            Status = "Pending";
            CalculatedAt = DateTime.UtcNow;
        }
    }
}
