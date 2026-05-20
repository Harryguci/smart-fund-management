using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartFund.Audit.Contracts;

namespace SmartFund.Audit.Ingest;

public sealed class AuditIngestClient(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    IHttpContextAccessor? httpContextAccessor,
    ILogger<AuditIngestClient> logger)
    : IAuditIngestClient
{
    public const string HttpClientName = "smartfund-audit-ingest";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public async Task RecordAsync(
        AuditRecordRequest request,
        AuditIngestMetadata? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var apiKey = configuration["AuditService:InternalApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            return;

        var correlationId = metadata?.CorrelationId
            ?? httpContextAccessor?.HttpContext?.Request.Headers[AuditIngestConstants.CorrelationIdHeaderName].ToString();

        var payload = request with
        {
            Details = AuditDetailsEnvelope.Build(request.Details, metadata),
        };

        try
        {
            var http = httpClientFactory.CreateClient(HttpClientName);
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            using var req = new HttpRequestMessage(HttpMethod.Post, AuditIngestConstants.InternalAuditLogPath)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };
            req.Headers.Add(AuditIngestConstants.InternalAuditHeaderName, apiKey);
            if (!string.IsNullOrWhiteSpace(correlationId))
                req.Headers.Add(AuditIngestConstants.CorrelationIdHeaderName, correlationId);

            var response = await http.SendAsync(req, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning(
                    "AuditService ingest returned {Status} for action {Action} entity {EntityId}: {Body}",
                    (int)response.StatusCode,
                    request.Action,
                    request.EntityId,
                    body);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "AuditService ingest failed for action {Action} entity {EntityId}",
                request.Action,
                request.EntityId);
        }
    }
}
