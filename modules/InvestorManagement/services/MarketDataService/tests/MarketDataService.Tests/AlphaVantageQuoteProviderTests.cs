using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MarketDataService.Api.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MarketDataService.Tests;

public sealed class AlphaVantageQuoteProviderTests
{
    [Fact]
    public void GlobalQuoteAdapter_maps_success_payload()
    {
        using var doc = JsonDocument.Parse("""
            {
              "Global Quote": {
                "01. symbol": "AAPL",
                "05. price": "189.1200",
                "06. volume": "112233",
                "07. latest trading day": "2026-03-21"
              }
            }
            """);

        var adapter = new AlphaVantageGlobalQuoteAdapter();
        var quote = adapter.Adapt(doc.RootElement);
        Assert.NotNull(quote);
        Assert.Equal("AAPL", quote!.Symbol);
        Assert.Equal(189.1200m, quote.LastPrice);
        Assert.Equal(112233, quote.Volume);
        Assert.NotNull(quote.ProviderTsUtc);
    }

    [Fact]
    public async Task AlphaVantageApiClient_treats_note_payload_as_failure()
    {
        var handler = new CapturingHandler("""
            { "Note": "Thank you for using Alpha Vantage! Our standard API rate limit is 25 requests per day." }
            """);
        var http = new HttpClient(handler);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:AlphaVantage:BaseUrl"] = "https://www.alphavantage.co",
                ["MarketData:Provider:AlphaVantage:QueryPath"] = "/query",
                ["MarketData:Provider:AlphaVantage:ApiKey"] = "test-token"
            })
            .Build();

        var client = new AlphaVantageApiClient(http, config, NullLogger<AlphaVantageApiClient>.Instance);
        using var response = await client.GetGlobalQuoteAsync("AAPL", CancellationToken.None);
        Assert.False(response.IsSuccess);
        Assert.NotNull(response.ErrorBody);
    }

    [Fact]
    public async Task AlphaVantageApiClient_sets_query_parameters()
    {
        var handler = new CapturingHandler("""
            { "Global Quote": { "01. symbol": "AAPL", "05. price": "10.1" } }
            """);
        var http = new HttpClient(handler);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:AlphaVantage:BaseUrl"] = "https://www.alphavantage.co",
                ["MarketData:Provider:AlphaVantage:QueryPath"] = "/query",
                ["MarketData:Provider:AlphaVantage:ApiKey"] = "test-token",
                ["MarketData:Provider:AlphaVantage:Entitlement"] = "delayed"
            })
            .Build();

        var client = new AlphaVantageApiClient(http, config, NullLogger<AlphaVantageApiClient>.Instance);
        using var response = await client.GetGlobalQuoteAsync("AAPL", CancellationToken.None);
        Assert.True(response.IsSuccess);

        var query = handler.LastRequest?.RequestUri?.Query ?? string.Empty;
        Assert.Contains("function=GLOBAL_QUOTE", query, StringComparison.Ordinal);
        Assert.Contains("symbol=AAPL", query, StringComparison.Ordinal);
        Assert.Contains("apikey=test-token", query, StringComparison.Ordinal);
        Assert.Contains("entitlement=delayed", query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Provider_returns_empty_when_throttled_payload()
    {
        var client = new FakeAlphaVantageApiClient
        {
            GlobalQuoteBySymbol =
            {
                ["AAPL"] = """{ "Note": "rate limited" }"""
            }
        };

        var provider = CreateProvider(client);
        var quotes = await provider.GetQuotesAsync(new[] { "AAPL" }, CancellationToken.None);
        Assert.Empty(quotes);
    }

    private static AlphaVantageQuoteProvider CreateProvider(FakeAlphaVantageApiClient client)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:AlphaVantage:QuoteFunction"] = "GLOBAL_QUOTE",
                ["MarketData:Provider:AlphaVantage:MinDelayBetweenRequestsMs"] = "0"
            })
            .Build();

        return new AlphaVantageQuoteProvider(
            client,
            new AlphaVantageGlobalQuoteAdapter(),
            new AlphaVantageBulkQuotesAdapter(),
            config,
            NullLogger<AlphaVantageQuoteProvider>.Instance);
    }

    private sealed class FakeAlphaVantageApiClient : IAlphaVantageApiClient
    {
        public Dictionary<string, string> GlobalQuoteBySymbol { get; } = new();

        public Task<AlphaVantageApiResponse> GetGlobalQuoteAsync(string symbol, CancellationToken ct)
        {
            if (!GlobalQuoteBySymbol.TryGetValue(symbol, out var json))
            {
                json = """{ "Global Quote": {} }""";
            }

            return Task.FromResult(AlphaVantageApiResponse.Success(JsonDocument.Parse(json)));
        }

        public Task<AlphaVantageApiResponse> GetRealtimeBulkQuotesAsync(IReadOnlyList<string> symbols, CancellationToken ct)
        {
            const string json = """{ "data": [] }""";
            return Task.FromResult(AlphaVantageApiResponse.Success(JsonDocument.Parse(json)));
        }
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly string _json;
        public HttpRequestMessage? LastRequest { get; private set; }

        public CapturingHandler(string json)
        {
            _json = json;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }
}
