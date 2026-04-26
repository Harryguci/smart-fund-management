using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace FundBalanceService.Api.Infrastructure;

internal sealed class NavTriggerService : INavTriggerService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<NavTriggerService> _logger;

    public NavTriggerService(HttpClient httpClient, ILogger<NavTriggerService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> TriggerNavCalculationAsync(
        string fundId,
        DateTime tradingDate,
        CancellationToken cancellationToken)
    {
        try
        {
            var request = new AccountingNavTriggerRequest
            {
                TradingDate = tradingDate,
                FundCode = fundId
            };

            var response = await _httpClient.PostAsJsonAsync(
                "/api/accounting/nav/calculate",
                request,
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "NAV calculation triggered successfully for fund {FundId} on {TradingDate:yyyy-MM-dd}",
                    fundId, tradingDate);
                return true;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogWarning(
                "NAV trigger for fund {FundId} returned {StatusCode}: {Body}",
                fundId, (int)response.StatusCode, body);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to trigger NAV calculation for fund {FundId} on {TradingDate:yyyy-MM-dd}",
                fundId, tradingDate);
            return false;
        }
    }

    private sealed class AccountingNavTriggerRequest
    {
        [JsonPropertyName("tradingDate")]
        public DateTime TradingDate { get; init; }

        [JsonPropertyName("fundCode")]
        public string FundCode { get; init; } = string.Empty;
    }
}
