using System;
using System.Threading.Tasks;

namespace AccountingService.Application.Contracts.Accounting
{
    public interface INavCalculatorService
    {
        Task<NavCalculationDto> CalculateNavAsync(DateTime tradingDate, Guid fundId);
    }
}
