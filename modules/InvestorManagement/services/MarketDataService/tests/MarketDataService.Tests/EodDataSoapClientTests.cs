using System.Net;
using System.Text;
using MarketDataService.Api.Infrastructure;
using MarketDataService.Api.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace MarketDataService.Tests;

public sealed class EodDataSoapClientTests
{
    [Fact]
    public async Task FetchDailyBarsAsync_parses_history_after_login()
    {
        var loginXml = """
            <?xml version="1.0"?>
            <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
              <soap:Body>
                <LoginResponse xmlns="https://ws.eoddata.com/Data">
                  <LoginResult Token="tok1" />
                </LoginResponse>
              </soap:Body>
            </soap:Envelope>
            """;

        var historyXml = """
            <?xml version="1.0"?>
            <soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">
              <soap:Body>
                <SymbolHistoryPeriodByDateRangeResponse xmlns="https://ws.eoddata.com/Data">
                  <SymbolHistoryPeriodByDateRangeResult Message="Success">
                    <QUOTE Symbol="AAPL" DateTime="2024-06-01" Open="10" High="11" Low="9" Close="10.5" Volume="500" />
                  </SymbolHistoryPeriodByDateRangeResult>
                </SymbolHistoryPeriodByDateRangeResponse>
              </soap:Body>
            </soap:Envelope>
            """;

        var handler = new QueueHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(loginXml, Encoding.UTF8, "text/xml") },
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(historyXml, Encoding.UTF8, "text/xml") });

        var http = new HttpClient(handler) { BaseAddress = new Uri("https://ws.eoddata.com/") };
        var options = new EodDataOptions
        {
            WebServiceUrl = "https://ws.eoddata.com/data.asmx",
            Username = "u",
            Password = "p",
            MinDelayBetweenRequestsMs = 0
        };
        var monitor = new FixedOptionsMonitor<EodDataOptions>(options);
        var client = new EodDataSoapClient(http, monitor, NullLogger<EodDataSoapClient>.Instance);

        var bars = await client.FetchDailyBarsAsync("NASDAQ", "AAPL", new DateTime(2024, 1, 1), new DateTime(2024, 12, 31), CancellationToken.None);

        Assert.Single(bars);
        Assert.Equal(10.5m, bars[0].Close);
        Assert.Equal(500L, bars[0].Volume);
        Assert.Equal(2, handler.RequestCount);
    }

    private sealed class QueueHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _queue;

        public QueueHttpMessageHandler(params HttpResponseMessage[] responses) =>
            _queue = new Queue<HttpResponseMessage>(responses);

        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(_queue.Dequeue());
        }
    }

    private sealed class FixedOptionsMonitor<T> : IOptionsMonitor<T> where T : class
    {
        public FixedOptionsMonitor(T value) => CurrentValue = value;

        public T CurrentValue { get; }

        public T Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }
}
