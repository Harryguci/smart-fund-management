using System;
using System.ComponentModel.DataAnnotations;

namespace AccountingService.Application.Contracts.Accounting
{
    public class CalculateNavRequest
    {
        [Required]
        public DateTime TradingDate { get; set; }

        [Required]
        public Guid FundId { get; set; }
    }
}
