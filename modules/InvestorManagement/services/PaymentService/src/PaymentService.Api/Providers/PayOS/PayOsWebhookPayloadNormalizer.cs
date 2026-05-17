using System.Text.Json;

namespace PaymentService.Api.Providers.PayOS;

internal static class PayOsWebhookPayloadNormalizer
{
    private static readonly JsonSerializerOptions StringDecodeOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// PayOS (or proxies) may send JSON that was escaped once, e.g. {\"code\":\"00\",...} instead of {"code":"00",...}.
    /// </summary>
    public static string Normalize(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return string.Empty;
        }

        var trimmed = payload.Trim();

        if (trimmed.Length >= 2 && trimmed[0] == '"')
        {
            try
            {
                var inner = JsonSerializer.Deserialize<string>(trimmed, StringDecodeOptions);
                if (!string.IsNullOrWhiteSpace(inner))
                {
                    return inner.Trim();
                }
            }
            catch (JsonException)
            {
                // fall through
            }
        }

        if (trimmed.StartsWith("{", StringComparison.Ordinal) && trimmed.Contains('\\', StringComparison.Ordinal))
        {
            if (IsValidJson(trimmed))
            {
                return trimmed;
            }

            var unescaped = trimmed.Replace("\\\"", "\"", StringComparison.Ordinal);
            if (IsValidJson(unescaped))
            {
                return unescaped;
            }
        }

        return trimmed;
    }

    private static bool IsValidJson(string text)
    {
        try
        {
            using var _ = JsonDocument.Parse(text);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
