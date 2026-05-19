using System;
using System.Threading;
using System.Threading.Tasks;
using AccountingService.Application.Accounting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartFund.Notification.Contracts.Events;

namespace AccountingService.Application.Integration;

/// <summary>
/// Publishes NAV-calculated notifications through the public API gateway (HTTPS),
/// for deployments where RabbitMQ is not reachable (e.g. AccountingService on a separate VPS).
/// </summary>
public sealed class HttpNavCalculationNotificationPublisher : INavCalculationNotificationPublisher
{
    private const string NavCalculatedPath = "/api/internal/notifications/events/nav-calculated";

    private readonly GatewayDistributedDataClient _gatewayClient;
    private readonly ILogger<HttpNavCalculationNotificationPublisher> _logger;
    private readonly bool _isConfigured;

    public HttpNavCalculationNotificationPublisher(
        GatewayDistributedDataClient gatewayClient,
        IConfiguration configuration,
        ILogger<HttpNavCalculationNotificationPublisher> logger)
    {
        _gatewayClient = gatewayClient;
        _logger = logger;
        _isConfigured = _gatewayClient.IsConfigured && _gatewayClient.CanAuthenticateWithoutHttpContext;
        if (!_isConfigured)
        {
            _logger.LogDebug(
                "HTTP NAV notifications disabled: configure DistributedData:GatewayBaseUrl and BearerToken or client credentials.");
        }
    }

    public async Task PublishNavCalculatedAsync(
        string fundCode,
        decimal navPerShare,
        DateTime calculationDate,
        string currency,
        bool usedStaleQuotes,
        CancellationToken cancellationToken = default)
    {
        if (!_isConfigured)
        {
            return;
        }

        var payload = new NavCalculatedEvent
        {
            FundId = fundCode,
            NavValue = navPerShare,
            CalculationDate = calculationDate.Date,
            Currency = currency,
            Status = "Completed",
            AsOf = DateTimeOffset.UtcNow,
            UsedStaleQuotes = usedStaleQuotes
        };

        try
        {
            await _gatewayClient.PostJsonAsync(NavCalculatedPath, payload, cancellationToken);
            _logger.LogInformation(
                "NAV calculated notification sent via gateway for fund {FundCode} on {CalculationDate:yyyy-MM-dd}",
                fundCode,
                calculationDate);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Failed to send NAV calculated notification via gateway for fund {FundCode}",
                fundCode);
        }
    }
}
