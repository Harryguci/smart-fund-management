using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Domain.Accounting;

namespace AccountingService.HttpApi.Controllers
{
    [Route("api/accounting/nav")]
    public class AccountingNavController : AbpController
    {
        private readonly INavCalculatorService _navCalculatorService;
        private readonly string _connectionString;

        public AccountingNavController(
            INavCalculatorService navCalculatorService,
            IConfiguration configuration)
        {
            _navCalculatorService = navCalculatorService;
            _connectionString = configuration.GetConnectionString("AccountingService")
                ?? throw new InvalidOperationException("Missing connection string: AccountingService");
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
        public ActionResult<PagedResultDto<NavCalculationDto>> GetResults(
            [FromQuery] Guid? fundId,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int skipCount = 0,
            [FromQuery] int maxResultCount = 10)
        {
            // NAV calculation history table is not provisioned in the shared DB yet; return empty page.
            return Ok(new PagedResultDto<NavCalculationDto>(0, new List<NavCalculationDto>()));
        }

        [HttpGet("results/{id}/details")]
        public ActionResult<NavCalculationDto> GetDetails(Guid id)
        {
            return NotFound();
        }

        [HttpGet("funds")]
        public async Task<ActionResult<List<FundListItemDto>>> GetFunds()
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            const string sql = @"
SELECT fund_id, name
FROM fund_balance.fund_admin_summaries
WHERE is_deleted = false
ORDER BY name;";
            await using var cmd = new NpgsqlCommand(sql, connection);
            await using var reader = await cmd.ExecuteReaderAsync();
            var dtos = new List<FundListItemDto>();
            while (await reader.ReadAsync())
            {
                dtos.Add(new FundListItemDto
                {
                    Id = Guid.TryParse(reader.GetString(0), out var parsedId) ? parsedId : Guid.Empty,
                    Code = reader.GetString(0),
                    Name = reader.GetString(1)
                });
            }

            return Ok(dtos);
        }
    }

    public class FundListItemDto
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
