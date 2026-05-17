using PaymentService.Api.Providers.PayOS;

namespace PaymentService.Tests;

public class PayOsWebhookPayloadNormalizerTests
{
    [Fact]
    public void Normalize_EscapedObjectLiteral_UnwrapsToValidJson()
    {
        const string escaped = "{\\\"code\\\":\\\"00\\\",\\\"desc\\\":\\\"success\\\",\\\"success\\\":true}";

        var normalized = PayOsWebhookPayloadNormalizer.Normalize(escaped);

        Assert.StartsWith("{\"code\"", normalized, StringComparison.Ordinal);
        Assert.DoesNotContain("\\\"", normalized, StringComparison.Ordinal);
    }

    [Fact]
    public void Normalize_JsonStringWrapper_UnwrapsInnerObject()
    {
        const string wrapped = "\"{\\\"code\\\":\\\"00\\\",\\\"success\\\":true}\"";

        var normalized = PayOsWebhookPayloadNormalizer.Normalize(wrapped);

        Assert.StartsWith("{", normalized);
        Assert.EndsWith("}", normalized);
    }

    [Fact]
    public void Normalize_ValidJson_PassesThrough()
    {
        const string valid = """{"code":"00","success":true}""";

        var normalized = PayOsWebhookPayloadNormalizer.Normalize(valid);

        Assert.Equal(valid, normalized);
    }
}
