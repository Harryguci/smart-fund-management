using System.Text.Json.Serialization;

namespace NotificationService.Api.Contracts;

/// <summary>
/// Event payload for sentiment.shift_detected (published by SentimentAnalysisService to SFMS.AIIntelligence).
/// </summary>
public sealed record SentimentShiftDetectedEvent
{
    [JsonPropertyName("event_type")]
    public string? EventType { get; init; }

    [JsonPropertyName("ticker")]
    public string? Ticker { get; init; }

    [JsonPropertyName("shift_type")]
    public string? ShiftType { get; init; }

    [JsonPropertyName("magnitude")]
    public double Magnitude { get; init; }

    [JsonPropertyName("current_sentiment")]
    public string? CurrentSentiment { get; init; }

    [JsonPropertyName("previous_sentiment")]
    public string? PreviousSentiment { get; init; }

    [JsonPropertyName("severity")]
    public string? Severity { get; init; }

    [JsonPropertyName("detected_at")]
    public string? DetectedAt { get; init; }
}
