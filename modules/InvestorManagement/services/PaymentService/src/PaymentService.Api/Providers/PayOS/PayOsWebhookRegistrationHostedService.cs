using Microsoft.Extensions.Options;
using PayOS;

namespace PaymentService.Api.Providers.PayOS;

/// <summary>
/// Registers the merchant webhook URL with PayOS on startup (Webhooks.ConfirmAsync).
/// Config WebhookUrl alone is not enough — PayOS will not call SFMS until confirmed.
/// </summary>
public sealed class PayOsWebhookRegistrationHostedService : IHostedService
{
    private readonly PayOsOptions _options;
    private readonly ILogger<PayOsWebhookRegistrationHostedService> _logger;

    public PayOsWebhookRegistrationHostedService(
        IOptions<PayOsOptions> options,
        ILogger<PayOsWebhookRegistrationHostedService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_options.IsConfigured || string.IsNullOrWhiteSpace(_options.WebhookUrl))
        {
            return;
        }

        try
        {
            using var client = new PayOSClient(new global::PayOS.PayOSOptions
            {
                ClientId = _options.ClientId,
                ApiKey = _options.ApiKey,
                ChecksumKey = _options.ChecksumKey
            });

            await client.Webhooks.ConfirmAsync(_options.WebhookUrl);
            _logger.LogInformation("PayOS webhook registered at {WebhookUrl}", _options.WebhookUrl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "PayOS webhook registration failed for {WebhookUrl}. Register manually in PayOS dashboard.",
                _options.WebhookUrl);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
