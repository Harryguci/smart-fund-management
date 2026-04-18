using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.AspNetCore.Mvc;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Domain.Accounting;

namespace AccountingService.HttpApi.Controllers
{
    [Route("api/accounting/nav")]
    [Authorize(Roles = "Accounting,FundOperation")]
    public class AccountingNavController : AbpController
    {
        private readonly INavCalculatorService _navCalculatorService;
        private readonly IRepository<NavCalculation, Guid> _navCalculationRepository;

        public AccountingNavController(
            INavCalculatorService navCalculatorService,
            IRepository<NavCalculation, Guid> navCalculationRepository)
        {
            _navCalculatorService = navCalculatorService;
            _navCalculationRepository = navCalculationRepository;
        }

        [HttpPost("calculate")]
        public async Task<ActionResult<NavCalculationDto>> CalculateNav([FromBody] CalculateNavRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _navCalculatorService.CalculateNavAsync(request.TradingDate, request.FundId);
            return Ok(result);
        }

        [HttpGet("results")]
        public async Task<ActionResult<PagedResultDto<NavCalculationDto>>> GetResults(
            [FromQuery] Guid? fundId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int skipCount = 0,
            [FromQuery] int maxResultCount = 10)
        {
            var queryable = await _navCalculationRepository.GetQueryableAsync();

            if (fundId.HasValue)
                queryable = queryable.Where(nc => nc.FundId == fundId.Value);
            if (startDate.HasValue)
                queryable = queryable.Where(nc => nc.CalculationDate >= startDate.Value);
            if (endDate.HasValue)
                queryable = queryable.Where(nc => nc.CalculationDate <= endDate.Value);

            var totalCount = queryable.Count();
            var items = queryable
                .OrderByDescending(nc => nc.CalculationDate)
                .Skip(skipCount)
                .Take(maxResultCount)
                .ToList();

            var dtos = items.Select(nc => new NavCalculationDto
            {
                Id = nc.Id,
                FundId = nc.FundId,
                FundCode = "", // Would need to join with Fund entity; leave empty for now
                CalculationDate = nc.CalculationDate,
                Status = nc.Status,
                TotalAssets = nc.TotalAssets,
                TotalLiabilities = nc.TotalLiabilities,
                OutstandingShares = nc.OutstandingShares,
                NavPerShare = nc.NavPerShare,
                CalculatedAt = nc.CalculatedAt,
                DetailsJson = nc.DetailsJson ?? string.Empty
            }).ToList();

            return new PagedResultDto<NavCalculationDto>(totalCount, dtos);
        }

        [HttpGet("results/{id}/details")]
        public async Task<ActionResult<NavCalculationDto>> GetDetails(Guid id)
        {
            var calculation = await _navCalculationRepository.FindAsync(id);
            if (calculation == null)
                return NotFound();

            // In a real scenario you might want to enrich with more detail (holdings, prices, etc.)
            var dto = new NavCalculationDto
            {
                Id = calculation.Id,
                FundId = calculation.FundId,
                FundCode = "", // Would need to join with Fund entity
                CalculationDate = calculation.CalculationDate,
                Status = calculation.Status,
                TotalAssets = calculation.TotalAssets,
                TotalLiabilities = calculation.TotalLiabilities,
                OutstandingShares = calculation.OutstandingShares,
                NavPerShare = calculation.NavPerShare,
                CalculatedAt = calculation.CalculatedAt,
                DetailsJson = calculation.DetailsJson ?? string.Empty
            };

            return Ok(dto);
        }
    }
}
