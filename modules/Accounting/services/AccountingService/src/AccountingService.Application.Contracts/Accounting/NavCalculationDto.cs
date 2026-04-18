using System;

namespace AccountingService.Application.Contracts.Accounting
{
    public class NavCalculationDto
    {
        public Guid Id { get; set; }
        public Guid FundId { get; set; }
        public string FundCode { get; set; } = string.Empty;
        public DateTime CalculationDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal TotalAssets { get; set; }
        public decimal TotalLiabilities { get; set; }
        public long OutstandingShares { get; set; }
        public decimal NavPerShare { get; set; }
        public DateTime CalculatedAt { get; set; }
        public string DetailsJson { get; set; } = string.Empty;
    }
}
