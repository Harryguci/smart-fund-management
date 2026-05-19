using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts;

namespace NotificationService.Api.Consumers;

public sealed class InvestorRegisteredConsumer : IConsumer<InvestorRegisteredIntegrationEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;
    private readonly ILogger<InvestorRegisteredConsumer> _logger;

    public InvestorRegisteredConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver,
        ILogger<InvestorRegisteredConsumer> logger)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<InvestorRegisteredIntegrationEvent> context)
    {
        var msg = context.Message;
        var roles = _roleResolver.GetNewInvestorSpecialistRoles();
        if (roles.Count == 0)
        {
            _logger.LogWarning("No specialist roles configured for investor registration notifications.");
            return;
        }

        var correlationId = string.IsNullOrWhiteSpace(msg.CorrelationId) ? msg.InvestorId.ToString("N") : msg.CorrelationId;
        var actionContext = string.IsNullOrWhiteSpace(msg.ActionContext) ? "pending_review" : msg.ActionContext;

        foreach (var role in roles)
        {
            await _orchestrator.EnqueueAsync(new SendNotificationCommand
            {
                RecipientType = NotificationRecipientType.Role,
                RecipientKey = role,
                Channels = [NotificationChannel.InApp],
                Title = "New investor registration requires review",
                Body = $"Investor {msg.FullName} ({msg.Email}) registered a new account.",
                Category = "InvestorRegistration",
                Severity = "info",
                SourceEvent = "investor.registered",
                SourceCorrelationId = correlationId,
                Variables = NotificationDeepLinkBuilder.ForInvestor(msg.InvestorId, actionContext)
            }, context.CancellationToken);
        }
    }
}
