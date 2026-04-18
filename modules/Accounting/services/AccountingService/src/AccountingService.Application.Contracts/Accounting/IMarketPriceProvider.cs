using System;
using System.Threading.Tasks;

namespace AccountingService.Application.Contracts.Accounting
{
    public interface IMarketPriceProvider
    {
        Task<decimal?> GetPriceAsync(string symbol, DateTime effectiveDate);
    }
}
