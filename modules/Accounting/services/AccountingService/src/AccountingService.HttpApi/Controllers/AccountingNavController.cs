using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using AccountingService.Application.Accounting;
using Npgsql;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;
using AccountingService.Accounting;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Domain.Accounting;

namespace AccountingService.HttpApi.Controllers
{
    [Route("api/accounting/nav")]
    public class AccountingNavController : AbpController
    {
        private readonly INavCalculatorService _navCalculatorService;
        private readonly GatewayDistributedDataClient _gatewayDataClient;
        private readonly string _connectionString;

        public AccountingNavController(
            INavCalculatorService navCalculatorService,
            GatewayDistributedDataClient gatewayDataClient,
            IConfiguration configuration)
        {
            _navCalculatorService = navCalculatorService;
            _gatewayDataClient = gatewayDataClient;
            _connectionString = configuration.GetConnectionString("AccountingService")
                ?? throw new InvalidOperationException("Missing connection string: AccountingService");
        }

        [HttpPost("calculate")]
        public async Task<ActionResult<NavCalculationDto>> CalculateNav([FromBody] CalculateNavRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var fundCode = request.FundCode?.Trim();
            var hasFundId = request.FundId.HasValue && request.FundId.Value != Guid.Empty;
            var hasFundCode = !string.IsNullOrEmpty(fundCode);
            if (!hasFundId && !hasFundCode)
            {
                ModelState.AddModelError(nameof(CalculateNavRequest.FundCode), "FundId or FundCode is required.");
                return BadRequest(ModelState);
            }

            var result = await _navCalculatorService.CalculateNavAsync(request.TradingDate, request.FundId, fundCode);
            return Ok(result);
        }

        [HttpGet("results")]
        public async Task<ActionResult<PagedResultDto<NavCalculationDto>>> GetResults(
            [FromQuery] Guid? fundId,
            [FromQuery] string? fundCode,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int skipCount = 0,
            [FromQuery] int maxResultCount = 500)
        {
            maxResultCount = Math.Clamp(maxResultCount, 1, 2000);
            skipCount = Math.Max(0, skipCount);
            var fundCodeTrimmed = fundCode?.Trim();

            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                await using (var ensureCmd = new NpgsqlCommand(NavCalculationRunsSchema.Ensure, connection))
                {
                    await ensureCmd.ExecuteNonQueryAsync();
                }

                var whereClauses = new List<string> { "TRUE" };

                if (fundId.HasValue && fundId.Value != Guid.Empty)
                    whereClauses.Add("fund_aggregate_id = @fundId");

                if (!string.IsNullOrEmpty(fundCodeTrimmed))
                    whereClauses.Add("fund_id = @fundCode");

                if (startDate.HasValue)
                    whereClauses.Add("calculation_date >= @startDate");

                if (endDate.HasValue)
                    whereClauses.Add("calculation_date < @endDateExclusive");

                var whereSql = string.Join(" AND ", whereClauses);

                long total;
                await using (var countCmd = new NpgsqlCommand(
                           $@"SELECT COUNT(*) FROM fund_balance.nav_calculation_runs WHERE {whereSql}",
                           connection))
                {
                    AddNavResultsParams(countCmd, fundId, fundCodeTrimmed, startDate, endDate);
                    var countObj = await countCmd.ExecuteScalarAsync();
                    total = countObj is long l ? l : Convert.ToInt64(countObj ?? 0L);
                }

                var items = new List<NavCalculationDto>();
                await using (var listCmd = new NpgsqlCommand(
                           $@"
SELECT id, fund_id, fund_aggregate_id, calculation_date, status,
       total_assets, total_liabilities, outstanding_shares, nav_per_share,
       calculated_at_utc, details_json
FROM fund_balance.nav_calculation_runs
WHERE {whereSql}
ORDER BY calculated_at_utc DESC
LIMIT @take OFFSET @skip",
                           connection))
                {
                    AddNavResultsParams(listCmd, fundId, fundCodeTrimmed, startDate, endDate);
                    listCmd.Parameters.AddWithValue("take", maxResultCount);
                    listCmd.Parameters.AddWithValue("skip", skipCount);
                    await using var reader = await listCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        var detailsJson = reader.IsDBNull(10) ? string.Empty : reader.GetString(10);
                        var rowFundCode = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                        rowFundCode = ResolveFundCodeForRow(rowFundCode, detailsJson);
                        var aggId = reader.IsDBNull(2) ? Guid.Empty : reader.GetGuid(2);

                        items.Add(new NavCalculationDto
                        {
                            Id = reader.GetGuid(0),
                            FundId = aggId,
                            FundCode = rowFundCode,
                            CalculationDate = reader.GetDateTime(3),
                            Status = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                            TotalAssets = reader.GetDecimal(5),
                            TotalLiabilities = reader.GetDecimal(6),
                            OutstandingShares = reader.GetInt64(7),
                            NavPerShare = reader.GetDecimal(8),
                            CalculatedAt = reader.GetDateTime(9),
                            DetailsJson = detailsJson
                        });
                    }
                }

                return Ok(new PagedResultDto<NavCalculationDto>(total, items));
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000" or "42703" or "42501")
            {
                return Ok(new PagedResultDto<NavCalculationDto>(0, new List<NavCalculationDto>()));
            }
        }

        private static void AddNavResultsParams(
            NpgsqlCommand cmd,
            Guid? fundId,
            string? fundCodeTrimmed,
            DateTime? startDate,
            DateTime? endDate)
        {
            if (fundId.HasValue && fundId.Value != Guid.Empty)
                cmd.Parameters.AddWithValue("fundId", fundId.Value);
            if (!string.IsNullOrEmpty(fundCodeTrimmed))
                cmd.Parameters.AddWithValue("fundCode", fundCodeTrimmed);
            if (startDate.HasValue)
            {
                var s = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc);
                cmd.Parameters.AddWithValue("startDate", s);
            }

            if (endDate.HasValue)
            {
                var endExclusive = DateTime.SpecifyKind(endDate.Value.Date, DateTimeKind.Utc).AddDays(1);
                cmd.Parameters.AddWithValue("endDateExclusive", endExclusive);
            }
        }

        private static string ResolveFundCodeForRow(string fundCodeFromJoin, string detailsJson)
        {
            if (!string.IsNullOrEmpty(fundCodeFromJoin))
                return fundCodeFromJoin;

            if (string.IsNullOrWhiteSpace(detailsJson))
                return string.Empty;

            try
            {
                using var doc = JsonDocument.Parse(detailsJson);
                if (doc.RootElement.TryGetProperty("fundCode", out var el))
                    return el.GetString() ?? string.Empty;
            }
            catch (JsonException)
            {
            }

            return string.Empty;
        }

        [HttpGet("results/{id}/details")]
        public async Task<ActionResult<NavCalculationDetailsDto>> GetDetails(Guid id)
        {
            try
            {
                await using var connection = new NpgsqlConnection(_connectionString);
                await connection.OpenAsync();

                await using (var ensureCmd = new NpgsqlCommand(NavCalculationRunsSchema.Ensure, connection))
                {
                    await ensureCmd.ExecuteNonQueryAsync();
                }

                await using var cmd = new NpgsqlCommand(
                    @"
SELECT id, fund_id, fund_aggregate_id, calculation_date, status,
       total_assets, total_liabilities, outstanding_shares, nav_per_share,
       calculated_at_utc, details_json
FROM fund_balance.nav_calculation_runs
WHERE id = @id
LIMIT 1",
                    connection);
                cmd.Parameters.AddWithValue("id", id);
                await using var reader = await cmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    return NotFound();

                var detailsJson = reader.IsDBNull(10) ? string.Empty : reader.GetString(10);
                var rowFundCode = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                rowFundCode = ResolveFundCodeForRow(rowFundCode, detailsJson);

                var calculation = new NavCalculationDto
                {
                    Id = reader.GetGuid(0),
                    FundId = reader.IsDBNull(2) ? Guid.Empty : reader.GetGuid(2),
                    FundCode = rowFundCode,
                    CalculationDate = reader.GetDateTime(3),
                    Status = reader.IsDBNull(4) ? string.Empty : reader.GetString(4),
                    TotalAssets = reader.GetDecimal(5),
                    TotalLiabilities = reader.GetDecimal(6),
                    OutstandingShares = reader.GetInt64(7),
                    NavPerShare = reader.GetDecimal(8),
                    CalculatedAt = reader.GetDateTime(9),
                    DetailsJson = detailsJson
                };

                var breakdown = NavCalculationDetailsBuilder.Parse(detailsJson);
                return Ok(new NavCalculationDetailsDto
                {
                    Calculation = calculation,
                    Holdings = breakdown.Holdings,
                    Liabilities = breakdown.Liabilities
                });
            }
            catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000" or "42703")
            {
                return NotFound();
            }
        }

        [HttpGet("funds")]
        public async Task<ActionResult<List<FundListItemDto>>> GetFunds()
        {
            if (_gatewayDataClient.IsConfigured)
            {
                var remoteFunds = await _gatewayDataClient.GetFundSummariesAsync(HttpContext.RequestAborted);
                return Ok(remoteFunds
                    .Where(fund => !string.IsNullOrWhiteSpace(fund.FundId))
                    .OrderBy(fund => fund.Name)
                    .ThenBy(fund => fund.FundId)
                    .Select(fund => new FundListItemDto
                    {
                        Id = Guid.Empty,
                        Code = fund.FundId,
                        Name = fund.Name
                    })
                    .ToList());
            }

            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();
            const string sql = @"
WITH accounting_funds AS (
    SELECT
        ""Id""   AS id,
        ""Code"" AS code,
        ""Name"" AS name
    FROM accounting.""Funds""
    WHERE COALESCE(""IsDeleted"", FALSE) = FALSE
),
summary_funds AS (
    SELECT
        NULL::uuid AS id,
        fund_id    AS code,
        name       AS name
    FROM fund_balance.fund_admin_summaries
    WHERE is_deleted = false
),
merged AS (
    SELECT id, code, name FROM accounting_funds
    UNION
    SELECT sf.id, sf.code, sf.name
    FROM summary_funds sf
    WHERE NOT EXISTS (
        SELECT 1
        FROM accounting_funds af
        WHERE af.code = sf.code
    )
)
SELECT id, code, name
FROM merged
ORDER BY name, code;";
            await using var cmd = new NpgsqlCommand(sql, connection);
            await using var reader = await cmd.ExecuteReaderAsync();
            var dtos = new List<FundListItemDto>();
            while (await reader.ReadAsync())
            {
                dtos.Add(new FundListItemDto
                {
                    Id = reader.IsDBNull(0) ? Guid.Empty : reader.GetGuid(0),
                    Code = reader.GetString(1),
                    Name = reader.GetString(2)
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
