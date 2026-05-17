using System.Text.Json;
using System.Text.Json.Serialization;
using FundBalanceService.Api.Infrastructure;

namespace FundBalanceService.Api.Tests;

public class PaymentConfirmedEventDeserializationTests
{
    [Theory]
    [InlineData("PayOS", "EWallet")]
    [InlineData("payOS", "eWallet")]
    [InlineData("4", "2")]
    public void Deserialize_PaymentPublishedPayload_Succeeds(string provider, string method)
    {
        var payload = $$"""
            {
              "transactionId": "d1f17a2a-4cf1-4f9c-a83f-14f9b9e54f68",
              "investorId": "3a214405-6f4e-a86e-1a51-748490329b01",
              "amount": 100000,
              "currency": "VND",
              "provider": "{{provider}}",
              "method": "{{method}}",
              "occurredAtUtc": "2026-05-16T18:00:00Z",
              "purpose": "WalletTopUp",
              "depositFlow": "checkout"
            }
            """;

        var evt = JsonSerializer.Deserialize<PaymentConfirmedEvent>(
            payload,
            PaymentEventJsonSerializerOptions.Options);

        Assert.NotNull(evt);
        Assert.Equal(PaymentProviderType.PayOS, evt!.Provider);
    }
}
