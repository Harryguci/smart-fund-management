namespace PaymentService.Api.Providers.PayOS;

public static class PayOsOrderCodeGenerator
{
    /// <summary>
    /// PayOS requires a positive integer order code. Derive a stable value from the transaction id.
    /// </summary>
    public static long FromTransactionId(Guid transactionId)
    {
        var bytes = transactionId.ToByteArray();
        var value = BitConverter.ToUInt64(bytes, 0) ^ BitConverter.ToUInt64(bytes, 8);
        value %= 9_000_000_000_000L;
        if (value < 1_000_000L)
        {
            value += 1_000_000L;
        }

        return (long)value;
    }
}
