namespace MarketDataService.Api.Infrastructure;

internal sealed class PollingStatus
{
    private readonly object _sync = new();

    public DateTimeOffset? LastPollStartedAt { get; private set; }
    public DateTimeOffset? LastPollCompletedAt { get; private set; }
    public int LastSymbolsCount { get; private set; }
    public int LastQuotesCount { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? LastErrorAt { get; private set; }

    public void MarkStarted(DateTimeOffset startedAt, int symbolsCount)
    {
        lock (_sync)
        {
            LastPollStartedAt = startedAt;
            LastSymbolsCount = symbolsCount;
            LastError = null;
            LastErrorAt = null;
        }
    }

    public void MarkCompleted(DateTimeOffset completedAt, int quotesCount)
    {
        lock (_sync)
        {
            LastPollCompletedAt = completedAt;
            LastQuotesCount = quotesCount;
        }
    }

    public void MarkError(DateTimeOffset errorAt, Exception ex)
    {
        lock (_sync)
        {
            LastErrorAt = errorAt;
            LastError = ex.Message;
        }
    }
}

