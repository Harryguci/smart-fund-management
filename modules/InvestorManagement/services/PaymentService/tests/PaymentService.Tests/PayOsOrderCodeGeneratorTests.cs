using PaymentService.Api.Providers.PayOS;

namespace PaymentService.Tests;

public class PayOsOrderCodeGeneratorTests
{
    [Fact]
    public void FromTransactionId_IsStableAndPositive()
    {
        var id = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");
        var code1 = PayOsOrderCodeGenerator.FromTransactionId(id);
        var code2 = PayOsOrderCodeGenerator.FromTransactionId(id);

        Assert.Equal(code1, code2);
        Assert.True(code1 >= 1_000_000L);
    }

    [Fact]
    public void FromTransactionId_ProducesDifferentCodesForDifferentTransactions()
    {
        var a = PayOsOrderCodeGenerator.FromTransactionId(Guid.NewGuid());
        var b = PayOsOrderCodeGenerator.FromTransactionId(Guid.NewGuid());

        Assert.NotEqual(a, b);
    }
}
