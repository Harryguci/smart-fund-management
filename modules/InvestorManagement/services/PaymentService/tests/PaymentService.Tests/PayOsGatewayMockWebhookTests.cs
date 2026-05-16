using PaymentService.Api.Providers.PayOS;
using PaymentService.Api.Models.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace PaymentService.Tests;

public class PayOsGatewayMockWebhookTests
{
    [Fact]
    public async Task ProcessWebhookAsync_MockPayload_CompletesWithOrderCode()
    {
        var gateway = new PayOsGateway(
            NullLogger<PayOsGateway>.Instance,
            Options.Create(new PayOsOptions()));

        var payload = """
            {
              "success": true,
              "data": { "orderCode": 1234567890, "amount": 100000 }
            }
            """;

        var result = await gateway.ProcessWebhookAsync(payload, string.Empty);

        Assert.True(result.IsValid);
        Assert.Equal(PaymentStatus.Completed, result.Status);
        Assert.Equal(1234567890L, result.PayOsOrderCode);
        Assert.Equal(100000m, result.Amount);
    }
}
