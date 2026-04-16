using MassTransit;
using Microsoft.Extensions.Options;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Options;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class InvestorRegisteredConsumer : IConsumer<InvestorRegisteredIntegrationEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly NotificationTargetOptions _targetOptions;
    private readonly ILogger<InvestorRegisteredConsumer> _logger;

    public InvestorRegisteredConsumer(
        INotificationOrchestrator orchestrator,
        IOptions<NotificationTargetOptions> targetOptions,
        ILogger<InvestorRegisteredConsumer> logger)
    {
        _orchestrator = orchestrator;
        _targetOptions = targetOptions.Value;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InvestorRegisteredIntegrationEvent> context)
    {
        var msg = context.Message;
        var roles = _targetOptions.NewInvestorSpecialistRoles
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (roles.Length == 0)
        {
            _logger.LogWarning("No specialist roles configured for investor registration notifications.");
            return;
        }

        foreach (var role in roles)
        {
            await _orchestrator.EnqueueAsync(new SendNotificationCommand
            {
                RecipientType = NotificationRecipientType.Role,
                RecipientKey = role,
                Channels = [NotificationChannel.InApp, NotificationChannel.Push],
                Title = "New investor registration requires review",
                Body = $"Investor {msg.FullName} ({msg.Email}) registered a new account.",
                Category = "InvestorRegistration",
                Severity = "info",
                SourceEvent = "investor.registered",
                SourceCorrelationId = string.IsNullOrWhiteSpace(msg.CorrelationId) ? msg.InvestorId.ToString("N") : msg.CorrelationId,
                Variables = new Dictionary<string, string>
                {
                    ["targetType"] = "investor",
                    ["targetId"] = msg.InvestorId.ToString(),
                    ["actionContext"] = string.IsNullOrWhiteSpace(msg.ActionContext) ? "pending_review" : msg.ActionContext
                }
            }, context.CancellationToken);
        }
    }
}
