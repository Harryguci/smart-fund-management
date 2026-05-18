using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FundBalanceService.Api.Contracts;

namespace FundBalanceService.Api.Infrastructure;

internal sealed class TradingPortfolioMoneyFlowClient : ITradingPortfolioMoneyFlowClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TradingPortfolioMoneyFlowClient> _logger;

    public TradingPortfolioMoneyFlowClient(HttpClient httpClient, ILogger<TradingPortfolioMoneyFlowClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task RecordCertificateSettlementAsync(
        string fundId,
        string settlementKey,
        CertificateMovementType movementType,
        decimal amount,
        string currency,
        Guid investorId,
        string? referenceId,
        string actor,
        CancellationToken cancellationToken)
    {
        var payload = new TradingCertificateSettlementRequest
        {
            FundId = fundId,
            SettlementKey = settlementKey,
            MovementType = movementType.ToString(),
            Amount = amount,
            Currency = currency,
            InvestorId = investorId,
            ReferenceId = referenceId
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/internal/trading/certificate-settlements")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.TryAddWithoutValidation("X-Actor", actor);

        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation(
                "Recorded portfolio money flow for certificate settlement {SettlementKey} on fund {FundId}",
                settlementKey,
                fundId);
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        _logger.LogError(
            "Failed to record portfolio money flow for settlement {SettlementKey}. Status={StatusCode} Body={Body}",
            settlementKey,
            (int)response.StatusCode,
            body);
        throw new InvalidOperationException(
            "Certificate units were updated but portfolio cash ledger sync failed. Retry execution or contact support.");
    }

    private sealed class TradingCertificateSettlementRequest
    {
        [JsonPropertyName("fundId")]
        public string FundId { get; init; } = string.Empty;

        [JsonPropertyName("settlementKey")]
        public string SettlementKey { get; init; } = string.Empty;

        [JsonPropertyName("movementType")]
        public string MovementType { get; init; } = string.Empty;

        [JsonPropertyName("amount")]
        public decimal Amount { get; init; }

        [JsonPropertyName("currency")]
        public string Currency { get; init; } = string.Empty;

        [JsonPropertyName("investorId")]
        public Guid InvestorId { get; init; }

        [JsonPropertyName("referenceId")]
        public string? ReferenceId { get; init; }
    }
}
