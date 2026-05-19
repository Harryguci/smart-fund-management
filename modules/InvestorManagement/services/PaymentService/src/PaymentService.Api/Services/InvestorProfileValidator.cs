using System.Text.Json;
using Microsoft.Extensions.Options;

namespace PaymentService.Api.Services;

public sealed class InvestorProfileValidator : IInvestorProfileValidator
{
    private static readonly HashSet<string> BlockedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Suspended",
        "Inactive",
        "Rejected"
    };

    private readonly HttpClient _httpClient;
    private readonly InvestorProfileOptions _options;
    private readonly ILogger<InvestorProfileValidator> _logger;

    public InvestorProfileValidator(
        HttpClient httpClient,
        IOptions<InvestorProfileOptions> options,
        ILogger<InvestorProfileValidator> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<InvestorProfileValidationResult> ValidateForDepositAsync(
        Guid investorUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            _logger.LogWarning(
                "InvestorProfile:BaseUrl is not configured; skipping investor validation for {UserId}",
                investorUserId);
            return new InvestorProfileValidationResult { IsValid = true, UserId = investorUserId };
        }

        var requestUri = $"{_options.BaseUrl.TrimEnd('/')}/api/internal/investors/profiles/by-user/{investorUserId}";
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        if (!string.IsNullOrWhiteSpace(_options.InternalApiKey))
        {
            request.Headers.TryAddWithoutValidation("X-Internal-Api-Key", _options.InternalApiKey);
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to validate investor profile for user {UserId}", investorUserId);
            return new InvestorProfileValidationResult
            {
                IsValid = false,
                ErrorMessage = "Unable to verify investor profile."
            };
        }

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new InvestorProfileValidationResult
            {
                IsValid = false,
                ErrorMessage = "Investor profile was not found."
            };
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Investor profile validation returned {StatusCode} for user {UserId}",
                (int)response.StatusCode,
                investorUserId);
            return new InvestorProfileValidationResult
            {
                IsValid = false,
                ErrorMessage = "Unable to verify investor profile."
            };
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = document.RootElement;

        if (root.TryGetProperty("status", out var statusEl))
        {
            var blocked = statusEl.ValueKind switch
            {
                JsonValueKind.String => BlockedStatuses.Contains(statusEl.GetString() ?? string.Empty),
                JsonValueKind.Number => statusEl.GetInt32() is 2 or 3 or 6,
                _ => false
            };

            if (blocked)
            {
                var statusLabel = statusEl.ValueKind == JsonValueKind.String
                    ? statusEl.GetString()
                    : statusEl.GetInt32().ToString();
                return new InvestorProfileValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Investor account status '{statusLabel}' does not allow deposits."
                };
            }
        }

        Guid? resolvedUserId = investorUserId;
        if (root.TryGetProperty("userId", out var userIdEl) && Guid.TryParse(userIdEl.GetString(), out var parsedUserId))
        {
            resolvedUserId = parsedUserId;
        }

        return new InvestorProfileValidationResult
        {
            IsValid = true,
            UserId = resolvedUserId
        };
    }
}
