using System;
using Volo.Abp.Domain.Entities.Auditing;

namespace SmartFundManagementSystemApplication.Domain.Accounting
{
    public class MarketPrice : FullAuditedAggregateRoot<Guid>
    {
        public string Symbol { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Currency { get; set; } = "VND";
        public string Source { get; set; } = string.Empty; // MarketDataService, Manual, etc.
        public DateTime EffectiveDate { get; set; }
        public DateTime RetrievedAt { get; set; }
        
        protected MarketPrice() { }
        
        public MarketPrice(
            Guid id,
            string symbol,
            decimal price,
            DateTime effectiveDate)
            : base(id)
        {
            Symbol = symbol;
            Price = price;
            EffectiveDate = effectiveDate;
            RetrievedAt = DateTime.UtcNow;
        }
    }
}
