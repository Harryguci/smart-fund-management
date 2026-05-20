using System.Text.Json.Serialization;

namespace SmartFund.Audit.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AuditEntityType
{
    Fund,
    Investor,
    Transaction,
    Compliance,
    System
}
