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
              { "symbol": "FPT", "price": 74800, "timestamp": "2026-03-05T12:00:00Z" },
              { "symbol": "VIC", "price": 207900, "timestamp": "2026-03-05T12:00:01Z" }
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
        var quotes = await provider.GetQuotesAsync(new[] { "FPT", "VIC" }, CancellationToken.None);

        Assert.Equal(2, quotes.Count);
        Assert.All(quotes, q => Assert.Equal("VND", q.Currency));
        Assert.Contains(quotes, q => q.Symbol == "FPT" && q.LastPrice == 74800m);
        Assert.Contains(quotes, q => q.Symbol == "VIC" && q.LastPrice == 207900m);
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

