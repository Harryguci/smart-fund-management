using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using AccountingService.Application.Contracts.Accounting;

namespace AccountingService.Application.Accounting;

public static class NavCalculationDetailsBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string Build(
        string? fundCode,
        string? source,
        IReadOnlyList<HoldingLineDto> holdings,
        IReadOnlyList<LiabilityLineDto> liabilities,
        object? extra = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["fundCode"] = fundCode,
            ["source"] = source,
            ["holdings"] = holdings,
            ["liabilities"] = liabilities
        };

        if (extra != null)
            payload["meta"] = extra;

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    public static NavCalculationDetailsDto Parse(string? detailsJson)
    {
        if (string.IsNullOrWhiteSpace(detailsJson))
            return new NavCalculationDetailsDto();

        try
        {
            using var doc = JsonDocument.Parse(detailsJson);
            var root = doc.RootElement;
            var holdings = root.TryGetProperty("holdings", out var holdingsEl)
                ? JsonSerializer.Deserialize<List<HoldingLineDto>>(holdingsEl.GetRawText(), JsonOptions)
                  ?? new List<HoldingLineDto>()
                : new List<HoldingLineDto>();
            var liabilities = root.TryGetProperty("liabilities", out var liabEl)
                ? JsonSerializer.Deserialize<List<LiabilityLineDto>>(liabEl.GetRawText(), JsonOptions)
                  ?? new List<LiabilityLineDto>()
                : new List<LiabilityLineDto>();

            if (holdings.Count > 0 || liabilities.Count > 0)
            {
                return new NavCalculationDetailsDto
                {
                    Holdings = holdings,
                    Liabilities = liabilities
                };
            }
        }
        catch (JsonException)
        {
        }

        return new NavCalculationDetailsDto();
    }
}
