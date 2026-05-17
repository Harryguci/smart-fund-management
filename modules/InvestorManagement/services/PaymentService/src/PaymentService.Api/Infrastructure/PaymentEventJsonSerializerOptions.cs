using System.Text.Json;
using System.Text.Json.Serialization;

namespace PaymentService.Api.Infrastructure;

internal static class PaymentEventJsonSerializerOptions
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters =
        {
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true)
        }
    };
}
