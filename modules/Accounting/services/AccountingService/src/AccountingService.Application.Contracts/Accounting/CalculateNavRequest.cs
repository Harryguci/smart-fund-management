using System;
using System.ComponentModel.DataAnnotations;

namespace AccountingService.Application.Contracts.Accounting
{
    public class CalculateNavRequest
    {
        [Required]
        public DateTime TradingDate { get; set; }

        /// <summary>Accounting aggregate id when it is a non-empty GUID.</summary>
        public Guid? FundId { get; set; }

        /// <summary>Business fund id / code (e.g. fund_balance.fund_id string).</summary>
        public string? FundCode { get; set; }
    }
}
