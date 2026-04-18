using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Application.Services;
using Volo.Abp.Uow;
using Volo.Abp;
using Microsoft.Extensions.Logging;
using AccountingService.Domain.Accounting;
using AccountingService.Application.Contracts.Accounting;

namespace AccountingService.Application.Accounting
{
    [RemoteService(IsEnabled = false)]
    public class NavCalculatorService : ApplicationService, INavCalculatorService
    {
        private readonly IRepository<Fund, Guid> _fundRepository;
        private readonly IRepository<Holding, Guid> _holdingRepository;
        private readonly IRepository<Liability, Guid> _liabilityRepository;
        private readonly IRepository<FundShareClass, Guid> _shareClassRepository;
        private readonly IRepository<NavCalculation, Guid> _navCalculationRepository;
        private readonly IMarketPriceProvider _priceProvider;
        private readonly ILogger<NavCalculatorService> _logger;

        public NavCalculatorService(
            IRepository<Fund, Guid> fundRepository,
            IRepository<Holding, Guid> holdingRepository,
            IRepository<Liability, Guid> liabilityRepository,
            IRepository<FundShareClass, Guid> shareClassRepository,
            IRepository<NavCalculation, Guid> navCalculationRepository,
            IMarketPriceProvider priceProvider,
            ILogger<NavCalculatorService> logger)
        {
            _fundRepository = fundRepository;
            _holdingRepository = holdingRepository;
            _liabilityRepository = liabilityRepository;
            _shareClassRepository = shareClassRepository;
            _navCalculationRepository = navCalculationRepository;
            _priceProvider = priceProvider;
            _logger = logger;
        }

        [UnitOfWork]
        public async Task<NavCalculationDto> CalculateNavAsync(DateTime tradingDate, Guid fundId)
        {
            var fund = await _fundRepository.GetAsync(fundId);
            if (fund == null)
                throw new UserFriendlyException("Fund not found");

            // Fetch holdings for the fund on the given date
            var holdings = await _holdingRepository.GetListAsync(h =>
                h.FundId == fundId && h.HoldingDate.Date == tradingDate.Date);
            
            // Sum assets
            decimal totalAssets = 0;
            foreach (var holding in holdings)
            {
                if (holding.SecurityType == "Cash")
                {
                    // Cash value is its quantity (assumed in fund currency)
                    totalAssets += holding.Quantity;
                }
                else
                {
                    var price = await _priceProvider.GetPriceAsync(holding.SecuritySymbol, tradingDate);
                    if (!price.HasValue)
                    {
                        // According to spec, halt calculation if missing price for significant holding.
                        // We treat any missing as significant.
                        _logger.LogWarning("Missing market price for symbol {Symbol} on {Date}", holding.SecuritySymbol, tradingDate);
                        throw new UserFriendlyException(
                            $"Missing market price for symbol {holding.SecuritySymbol} on {tradingDate:yyyy-MM-dd}");
                    }
                    totalAssets += holding.Quantity * price.Value;
                }
            }

            // Sum liabilities
            var liabilities = await _liabilityRepository.GetListAsync(l =>
                l.FundId == fundId && l.AccruedDate.Date == tradingDate.Date && l.Status != "Paid");
            decimal totalLiabilities = liabilities.Sum(l => l.Amount);

            // Get total outstanding shares for the fund's share class (assuming single class for now)
            var shareClass = await _shareClassRepository.FirstOrDefaultAsync(sc =>
                sc.FundId == fundId && sc.EffectiveDate.Date <= tradingDate.Date && sc.IsActive);
            if (shareClass == null)
                throw new UserFriendlyException("No active share class found for the fund on the given date");

            long outstandingShares = shareClass.OutstandingShares;
            decimal navPerShare;

            if (outstandingShares == 0)
            {
                // New fund: use initial NAV
                navPerShare = shareClass.InitialNav;
            }
            else
            {
                navPerShare = (totalAssets - totalLiabilities) / outstandingShares;
            }

            // Create and save calculation
            var navCalculation = new NavCalculation(
                GuidGenerator.Create(),
                fundId,
                tradingDate)
            {
                Status = "Completed",
                TotalAssets = totalAssets,
                TotalLiabilities = totalLiabilities,
                OutstandingShares = outstandingShares,
                NavPerShare = navPerShare,
                CalculatedAt = DateTime.UtcNow,
                DetailsJson = "{}" // In a real scenario, serialize details
            };
            await _navCalculationRepository.InsertAsync(navCalculation, autoSave: true);

            // Map to DTO
            return new NavCalculationDto
            {
                Id = navCalculation.Id,
                FundId = navCalculation.FundId,
                FundCode = fund.Code,
                CalculationDate = navCalculation.CalculationDate,
                Status = navCalculation.Status,
                TotalAssets = navCalculation.TotalAssets,
                TotalLiabilities = navCalculation.TotalLiabilities,
                OutstandingShares = navCalculation.OutstandingShares,
                NavPerShare = navCalculation.NavPerShare,
                CalculatedAt = navCalculation.CalculatedAt,
                DetailsJson = navCalculation.DetailsJson ?? string.Empty
            };
        }
    }
}
