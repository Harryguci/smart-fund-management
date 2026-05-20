using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SmartFund.Audit.Contracts;
using SmartFund.Audit.Ingest;

namespace SmartFund.Audit.Ingest.Tests;

public class AuditIngestClientTests
{
    [Fact]
    public async Task RecordAsync_sends_api_key_correlation_and_camelCase_body()
    {
        HttpRequestMessage? captured = null;
        string? capturedBody = null;
        var handler = new CapturingHandler(async request =>
        {
            captured = request;
            capturedBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AuditService:BaseUrl"] = "http://audit.test/",
                ["AuditService:InternalApiKey"] = "secret-key",
            })
            .Build());
        services.AddHttpContextAccessor();
        services.AddLogging(builder => builder.AddProvider(NullLoggerProvider.Instance));
        services.AddHttpClient(AuditIngestClient.HttpClientName, client =>
            {
                client.BaseAddress = new Uri("http://audit.test/");
            })
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddSingleton<IAuditIngestClient, AuditIngestClient>();

        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IAuditIngestClient>();

        await client.RecordAsync(
            new AuditRecordRequest
            {
                UserId = "user-1",
                Action = "Test.Action",
                EntityType = AuditEntityType.Transaction,
                EntityId = "tx-1",
            },
            new AuditIngestMetadata
            {
                SourceService = "TestService",
                CorrelationId = "corr-abc",
            });

        Assert.NotNull(captured);
        Assert.Equal(HttpMethod.Post, captured!.Method);
        Assert.Equal(new Uri("http://audit.test/api/internal/audit/log"), captured.RequestUri);
        Assert.Equal("secret-key", captured.Headers.GetValues(AuditIngestConstants.InternalAuditHeaderName).Single());
        Assert.Equal("corr-abc", captured.Headers.GetValues(AuditIngestConstants.CorrelationIdHeaderName).Single());

        Assert.Contains("\"entityType\":\"transaction\"", capturedBody!, StringComparison.Ordinal);
        Assert.Contains("TestService", capturedBody!, StringComparison.Ordinal);
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public CapturingHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler) =>
            _handler = handler;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            _handler(request);
    }
}
