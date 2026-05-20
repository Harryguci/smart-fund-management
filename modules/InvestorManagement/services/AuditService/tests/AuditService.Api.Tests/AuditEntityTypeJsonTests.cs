using System.Text.Json;
using System.Text.Json.Serialization;
using AuditService.Api.Contracts;

namespace AuditService.Api.Tests;

public class AuditEntityTypeJsonTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    [Fact]
    public void Enum_serializes_to_camel_string_for_frontend_parity()
    {
        var dto = new AuditEntryDto
        {
            Id = "550e8400-e29b-41d4-a716-446655440000",
            Timestamp = DateTimeOffset.Parse("2026-05-01T12:00:00Z"),
            UserId = "u",
            Action = "a",
            EntityType = AuditEntityTypeDto.Compliance,
            EntityId = "e",
        };

        var json = JsonSerializer.Serialize(dto, Options);
        Assert.Contains("\"entityType\":\"compliance\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Enum_deserializes_from_lowercase_string()
    {
        const string json = """
            {"userId":"u","action":"a","entityType":"fund","entityId":"f1"}
            """;
        var dto = JsonSerializer.Deserialize<CreateAuditEntryRequestDto>(json, Options);
        Assert.NotNull(dto);
        Assert.Equal(AuditEntityTypeDto.Fund, dto.EntityType);
    }
}
