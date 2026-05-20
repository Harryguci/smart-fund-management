using System.IO;
using System.Net.Http.Headers;
using System.Text;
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
    private const string DebugLogPath = @"E:\Finace\SmartFund\debug-6b2398.log";
    private const string DebugSessionId = "6b2398";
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
        var runId = "pre-fix-submit";

        // #region agent log
        DebugLog(
            runId: runId,
            hypothesisId: "S1-S2",
            location: "ComplianceClient.ValidateTradeAsync:config",
            message: "Compliance base URL resolved",
            data: new
            {
                ConfigBaseUrl = _config["ComplianceService:BaseUrl"],
                ResolvedBaseUrl = baseUrl,
                TargetUrl = url
            });
        // #endregion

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

        // #region agent log
        DebugLog(
            runId: runId,
            hypothesisId: "S3",
            location: "ComplianceClient.ValidateTradeAsync:before-send",
            message: "Sending compliance validation request",
            data: new
            {
                request.PortfolioId,
                request.Symbol,
                request.Quantity,
                request.OrderType,
                HasBearerToken = !string.IsNullOrWhiteSpace(bearerToken)
            });
        // #endregion

        var bypassOnUnavailable = _config.GetValue("ComplianceService:BypassOnUnavailable", defaultValue: false);

        HttpResponseMessage res;
        try
        {
            res = await _http.SendAsync(req, ct);
        }
        catch (HttpRequestException ex)
        {
            // #region agent log
            DebugLog(
                runId: runId,
                hypothesisId: "S4-S5",
                location: "ComplianceClient.ValidateTradeAsync:send-exception",
                message: "Compliance HTTP call failed",
                data: new
                {
                    ExceptionType = ex.GetType().FullName,
                    ex.Message,
                    TargetUrl = url
                });
            // #endregion

            if (bypassOnUnavailable)
            {
                return new ComplianceValidationResponseDto(
                    ValidationStatus: ComplianceValidationStatus.Pass,
                    Message: $"Compliance service connection failed ({ex.Message}), validation bypassed",
                    BreachCode: null,
                    BreachDescription: null,
                    Severity: null,
                    SuggestedAction: null);
            }

            return ComplianceUnavailableFailure(
                $"Compliance service connection failed ({ex.Message}); pre-trade check not completed.");
        }

        if (!res.IsSuccessStatusCode)
        {
            if (bypassOnUnavailable)
            {
                return new ComplianceValidationResponseDto(
                    ValidationStatus: ComplianceValidationStatus.Pass,
                    Message: $"Compliance service unavailable (HTTP {res.StatusCode}), validation bypassed",
                    BreachCode: null,
                    BreachDescription: null,
                    Severity: null,
                    SuggestedAction: null);
            }

            return ComplianceUnavailableFailure(
                $"Compliance service returned HTTP {(int)res.StatusCode} {res.StatusCode}; pre-trade check not completed.");
        }

        var raw = await res.Content.ReadAsStringAsync(ct);
        var validationResult = JsonSerializer.Deserialize<ComplianceValidationResponseDto>(raw, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (validationResult is not null)
        {
            return validationResult;
        }

        if (bypassOnUnavailable)
        {
            return new ComplianceValidationResponseDto(
                ValidationStatus: ComplianceValidationStatus.Pass,
                Message: "Unable to parse compliance validation response, validation bypassed",
                BreachCode: null,
                BreachDescription: null,
                Severity: null,
                SuggestedAction: null);
        }

        return ComplianceUnavailableFailure("Unable to parse compliance validation response; pre-trade check not completed.");
    }

    private static ComplianceValidationResponseDto ComplianceUnavailableFailure(string message)
    {
        return new ComplianceValidationResponseDto(
            ValidationStatus: ComplianceValidationStatus.Fail,
            Message: message,
            BreachCode: "COMPLIANCE_UNAVAILABLE",
            BreachDescription: "Compliance service did not return a successful validation result.",
            Severity: "High",
            SuggestedAction: "Retry when ComplianceService is healthy or set ComplianceService:BypassOnUnavailable=true only for non-production.");
    }

    private static void DebugLog(string runId, string hypothesisId, string location, string message, object data)
    {
        try
        {
            var payload = new
            {
                sessionId = DebugSessionId,
                runId,
                hypothesisId,
                location,
                message,
                data,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            File.AppendAllText(DebugLogPath, JsonSerializer.Serialize(payload) + Environment.NewLine, Encoding.UTF8);
        }
        catch
        {
            // avoid breaking request flow when debug logging fails
        }
    }
}