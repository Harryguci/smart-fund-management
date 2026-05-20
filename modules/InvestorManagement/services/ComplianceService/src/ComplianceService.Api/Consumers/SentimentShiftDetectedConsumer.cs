using ComplianceService.Api.Contracts;
using ComplianceService.Api.Infrastructure;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ComplianceService.Api.Consumers;

/// <summary>
/// Consumes sentiment.shift_detected events from the SFMS.AIIntelligence exchange.
/// Creates compliance breaches for high-severity sentiment shifts (FR-CP-03).
/// </summary>
public sealed class SentimentShiftDetectedConsumer : IConsumer<SentimentShiftDetectedEvent>
{
    private const string RuleCode = "SENTIMENT_SHIFT";
    private const string MarketFundId = "MARKET";

    private readonly ILogger<SentimentShiftDetectedConsumer> _logger;
    private readonly IComplianceBreachRepository _breachRepository;
    private readonly ComplianceOptions _options;

    public SentimentShiftDetectedConsumer(
        ILogger<SentimentShiftDetectedConsumer> logger,
        IComplianceBreachRepository breachRepository,
        IOptions<ComplianceOptions> options)
    {
        _logger = logger;
        _breachRepository = breachRepository;
        _options = options.Value;
    }

    public async Task Consume(ConsumeContext<SentimentShiftDetectedEvent> context)
    {
        var msg = context.Message;
        _logger.LogInformation(
            "Sentiment shift detected: Ticker={Ticker}, ShiftType={ShiftType}, Magnitude={Magnitude}, " +
            "Current={CurrentSentiment}, Previous={PreviousSentiment}, Severity={Severity}, DetectedAt={DetectedAt}",
            msg.Ticker,
            msg.ShiftType,
            msg.Magnitude,
            msg.CurrentSentiment,
            msg.PreviousSentiment,
            msg.Severity,
            msg.DetectedAt);

        if (!ShouldCreateBreach(msg))
        {
            return;
        }

        var ticker = string.IsNullOrWhiteSpace(msg.Ticker) ? "UNKNOWN" : msg.Ticker.Trim().ToUpperInvariant();
        var severity = MapSeverity(msg.Severity);

        await _breachRepository.CreateBreachAsync(
            new CreateComplianceBreachDto
            {
                FundId = MarketFundId,
                FundName = _options.DefaultFundName,
                RuleCode = RuleCode,
                RuleDescription = $"Sentiment shift detected for {ticker}: {msg.PreviousSentiment} → {msg.CurrentSentiment}",
                Severity = severity,
                MetricName = "shiftMagnitude",
                MetricValue = Convert.ToDecimal(msg.Magnitude),
                LimitValue = 0.5m,
                Currency = null,
            },
            context.CancellationToken);

        _logger.LogWarning(
            "Compliance breach created for sentiment shift on {Ticker} with severity {Severity}",
            ticker,
            severity);
    }

    private static bool ShouldCreateBreach(SentimentShiftDetectedEvent msg)
    {
        if (string.Equals(msg.Severity, "critical", StringComparison.OrdinalIgnoreCase)
            || string.Equals(msg.Severity, "high", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return msg.Magnitude >= 0.5;
    }

    private static ComplianceSeverityDto MapSeverity(string? severity)
    {
        return severity?.ToLowerInvariant() switch
        {
            "critical" => ComplianceSeverityDto.Critical,
            "high" => ComplianceSeverityDto.High,
            "medium" => ComplianceSeverityDto.Medium,
            _ => ComplianceSeverityDto.Low,
        };
    }
}
