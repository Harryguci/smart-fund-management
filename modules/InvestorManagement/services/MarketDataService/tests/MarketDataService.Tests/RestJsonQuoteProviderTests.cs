using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Text;
using MarketDataService.Api.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MarketDataService.Tests;

public sealed class RestJsonQuoteProviderTests
{
    [Fact]
    public async Task GetQuotesAsync_parses_array_payload()
    {
        var json = """
            [
              { "symbol": "AAPL", "price": 123.45, "timestamp": "2026-03-05T12:00:00Z" },
              { "symbol": "MSFT", "price": 456.78, "timestamp": "2026-03-05T12:00:01Z" }
            ]
            """;

        var handler = new StaticResponseHandler(json);
        var http = new HttpClient(handler);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:BaseUrl"] = "http://example",
                ["MarketData:Provider:QuotesPath"] = "/quotes",
                ["MarketData:Provider:SymbolField"] = "symbol",
                ["MarketData:Provider:PriceField"] = "price",
                ["MarketData:Provider:TimestampField"] = "timestamp"
            })
            .Build();

        var provider = new RestJsonQuoteProvider(http, config, NullLogger<RestJsonQuoteProvider>.Instance);
        var quotes = await provider.GetQuotesAsync(new[] { "AAPL", "MSFT" }, CancellationToken.None);

        Assert.Equal(2, quotes.Count);
        Assert.Contains(quotes, q => q.Symbol == "AAPL" && q.LastPrice == 123.45m);
        Assert.Contains(quotes, q => q.Symbol == "MSFT" && q.LastPrice == 456.78m);
    }

    private sealed class StaticResponseHandler : HttpMessageHandler
    {
        private readonly string _content;

        public StaticResponseHandler(string content)
        {
            _content = content;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_content, Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }
}

