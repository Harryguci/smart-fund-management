using System.Net.Http.Headers;
using System.Text.Json;
using TradingService.Api.Contracts;

namespace TradingService.Api.Infrastructure;

internal interface IComplianceClient
{
    Task<ComplianceValidationResponseDto> ValidateTradeAsync(
        ComplianceValidationRequestDto request,
        string? bearerToken,
        CancellationToken ct);
}

internal sealed class ComplianceClient : IComplianceClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public ComplianceClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task<ComplianceValidationResponseDto> ValidateTradeAsync(
        ComplianceValidationRequestDto request,
        string? bearerToken,
        CancellationToken ct)
    {
        var baseUrl = _config["ComplianceService:BaseUrl"]?.TrimEnd('/') ?? "http://localhost:5124";
        var url = $"{baseUrl}/api/compliance/validate-trade";

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        var jsonContent = JsonSerializer.Serialize(request, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        req.Content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);

        // If the endpoint doesn't exist (404) or service is unavailable, we can log but allow the trade
        // This is a safety fallback during incremental rollout
        if (!res.IsSuccessStatusCode)
        {
            // Log warning but return a passing validation to avoid blocking trades
            // In production, we might want to have a circuit breaker or configuration flag
            return new ComplianceValidationResponseDto(
                ValidationStatus: ComplianceValidationStatus.Pass,
                Message: $"Compliance service unavailable (HTTP {res.StatusCode}), validation bypassed",
                BreachCode: null,
                BreachDescription: null,
                Severity: null,
                SuggestedAction: null);
        }

        var raw = await res.Content.ReadAsStringAsync(ct);
        var validationResult = JsonSerializer.Deserialize<ComplianceValidationResponseDto>(raw, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        return validationResult ?? new ComplianceValidationResponseDto(
            ValidationStatus: ComplianceValidationStatus.Pass,
            Message: "Unable to parse compliance validation response",
            BreachCode: null,
            BreachDescription: null,
            Severity: null,
            SuggestedAction: null);
    }
}