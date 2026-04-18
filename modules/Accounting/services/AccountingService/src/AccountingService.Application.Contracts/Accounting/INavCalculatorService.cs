using System;
using System.Threading.Tasks;
using Volo.Abp;

namespace AccountingService.Application.Contracts.Accounting
{
    [RemoteService(IsEnabled = false)]
    public interface INavCalculatorService
    {
        Task<NavCalculationDto> CalculateNavAsync(DateTime tradingDate, Guid? fundId, string? fundCode);
    }
}
