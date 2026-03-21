using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MarketDataService.Api.Providers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace MarketDataService.Tests;

public sealed class MassiveQuoteProviderTests
{
    [Fact]
    public async Task GetQuotesAsync_snapshot_success_maps_quotes()
    {
        var client = new FakeMassiveApiClient
        {
            SnapshotJson = """
                {
                  "results": [
                    {
                      "ticker": "AAPL",
                      "type": "stocks",
                      "last_trade": { "price": 189.12, "q": 123, "last_updated": 1710000000000000000 },
                      "last_quote": { "bid": 189.10, "ask": 189.14, "last_updated": 1710000000000000000 },
                      "session": { "volume": 1000 }
                    }
                  ]
                }
                """
        };

        var provider = CreateProvider(client);
        var quotes = await provider.GetQuotesAsync(new[] { "AAPL" }, CancellationToken.None);

        Assert.Single(quotes);
        Assert.Equal("AAPL", quotes[0].Symbol);
        Assert.Equal(189.12m, quotes[0].LastPrice);
        Assert.Equal(189.10m, quotes[0].Bid);
        Assert.Equal(189.14m, quotes[0].Ask);
        Assert.Equal(1000, quotes[0].Volume);
    }

    [Fact]
    public async Task GetQuotesAsync_snapshot_partial_uses_fallback()
    {
        var client = new FakeMassiveApiClient
        {
            SnapshotJson = """
                {
                  "results": [
                    {
                      "ticker": "AAPL",
                      "type": "stocks",
                      "last_trade": { "price": 189.12, "q": 123, "last_updated": 1710000000000000000 },
                      "last_quote": { "bid": 189.10, "ask": 189.14, "last_updated": 1710000000000000000 }
                    },
                    {
                      "ticker": "MSFT",
                      "error": "NOT_FOUND",
                      "message": "Ticker not found"
                    }
                  ]
                }
                """,
            LastTradeBySymbol =
            {
                ["MSFT"] = """
                    { "results": { "T": "MSFT", "p": 410.55, "q": 456, "t": 1710000000000000000 }, "status": "OK" }
                    """
            },
            LastQuoteBySymbol =
            {
                ["MSFT"] = """
                    { "results": { "p": 410.50, "P": 410.60, "t": 1710000000000000000 }, "status": "OK" }
                    """
            }
        };

        var provider = CreateProvider(client);
        var quotes = await provider.GetQuotesAsync(new[] { "AAPL", "MSFT" }, CancellationToken.None);

        Assert.Equal(2, quotes.Count);
        Assert.Contains(quotes, q => q.Symbol == "AAPL" && q.LastPrice == 189.12m);
        Assert.Contains(quotes, q => q.Symbol == "MSFT" && q.LastPrice == 410.55m && q.Bid == 410.50m && q.Ask == 410.60m);
    }

    [Fact]
    public async Task GetQuotesAsync_snapshot_failure_returns_empty_without_throwing()
    {
        var client = new FakeMassiveApiClient
        {
            SnapshotFailure = true
        };

        var provider = CreateProvider(client);
        var quotes = await provider.GetQuotesAsync(new[] { "AAPL" }, CancellationToken.None);

        Assert.Empty(quotes);
    }

    [Fact]
    public async Task MassiveApiClient_appends_apiKey_query_by_default()
    {
        var handler = new CapturingHandler("""
            { "results": [], "status": "OK" }
            """);
        var http = new HttpClient(handler);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:Massive:BaseUrl"] = "https://api.massive.com",
                ["MarketData:Provider:Massive:ApiKey"] = "test-token",
                ["MarketData:Provider:Massive:ApiKeyLocation"] = "Query",
                ["MarketData:Provider:Massive:ApiKeyQueryParam"] = "apiKey",
                ["MarketData:Provider:Massive:SnapshotPath"] = "/v3/snapshot"
            })
            .Build();

        var client = new MassiveApiClient(http, config, NullLogger<MassiveApiClient>.Instance);
        using var response = await client.GetSnapshotAsync(new[] { "AAPL" }, CancellationToken.None);

        Assert.True(response.IsSuccess);
        Assert.NotNull(handler.LastRequest);
        Assert.Null(handler.LastRequest!.Headers.Authorization);
        var query = handler.LastRequest.RequestUri?.Query ?? string.Empty;
        Assert.Contains("apiKey=test-token", query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MassiveApiClient_sets_authorization_header_when_ApiKeyLocation_Authorization()
    {
        var handler = new CapturingHandler("""
            { "results": [], "status": "OK" }
            """);
        var http = new HttpClient(handler);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:Massive:BaseUrl"] = "https://api.massive.com",
                ["MarketData:Provider:Massive:ApiKey"] = "test-token",
                ["MarketData:Provider:Massive:ApiKeyLocation"] = "Authorization",
                ["MarketData:Provider:Massive:AuthScheme"] = "Bearer",
                ["MarketData:Provider:Massive:SnapshotPath"] = "/v3/snapshot"
            })
            .Build();

        var client = new MassiveApiClient(http, config, NullLogger<MassiveApiClient>.Instance);
        using var response = await client.GetSnapshotAsync(new[] { "AAPL" }, CancellationToken.None);

        Assert.True(response.IsSuccess);
        Assert.NotNull(handler.LastRequest);
        Assert.NotNull(handler.LastRequest!.Headers.Authorization);
        Assert.Equal("Bearer", handler.LastRequest.Headers.Authorization!.Scheme);
        Assert.Equal("test-token", handler.LastRequest.Headers.Authorization.Parameter);
        var query = handler.LastRequest.RequestUri?.Query ?? string.Empty;
        Assert.DoesNotContain("apiKey=", query, StringComparison.Ordinal);
    }

    private static MassiveQuoteProvider CreateProvider(FakeMassiveApiClient client)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MarketData:Provider:Massive:EnablePerSymbolFallback"] = "true",
                ["MarketData:Provider:Massive:SnapshotBatchSize"] = "200"
            })
            .Build();

        return new MassiveQuoteProvider(
            client,
            new MassiveSnapshotAdapter(),
            new MassiveLastTradeAdapter(),
            new MassiveLastQuoteAdapter(),
            config,
            NullLogger<MassiveQuoteProvider>.Instance);
    }

    private sealed class FakeMassiveApiClient : IMassiveApiClient
    {
        public string SnapshotJson { get; init; } = """{ "results": [] }""";
        public bool SnapshotFailure { get; init; }
        public Dictionary<string, string> LastTradeBySymbol { get; } = new();
        public Dictionary<string, string> LastQuoteBySymbol { get; } = new();

        public Task<MassiveApiResponse> GetSnapshotAsync(IReadOnlyList<string> symbols, CancellationToken ct)
        {
            if (SnapshotFailure) return Task.FromResult(MassiveApiResponse.Failure(HttpStatusCode.InternalServerError, "failed"));
            return Task.FromResult(MassiveApiResponse.Success(JsonDocument.Parse(SnapshotJson)));
        }

        public Task<MassiveApiResponse> GetLastTradeAsync(string symbol, CancellationToken ct)
        {
            if (!LastTradeBySymbol.TryGetValue(symbol, out var json))
            {
                return Task.FromResult(MassiveApiResponse.Failure(HttpStatusCode.NotFound, "missing"));
            }

            return Task.FromResult(MassiveApiResponse.Success(JsonDocument.Parse(json)));
        }

        public Task<MassiveApiResponse> GetLastQuoteAsync(string symbol, CancellationToken ct)
        {
            if (!LastQuoteBySymbol.TryGetValue(symbol, out var json))
            {
                return Task.FromResult(MassiveApiResponse.Failure(HttpStatusCode.NotFound, "missing"));
            }

            return Task.FromResult(MassiveApiResponse.Success(JsonDocument.Parse(json)));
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
