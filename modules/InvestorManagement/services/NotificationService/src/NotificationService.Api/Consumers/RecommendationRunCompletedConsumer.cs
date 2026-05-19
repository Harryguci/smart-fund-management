using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Consumers;

public sealed class RecommendationRunCompletedConsumer : IConsumer<RecommendationRunCompletedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public RecommendationRunCompletedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<RecommendationRunCompletedEvent> context)
    {
        var msg = context.Message;
        var correlationId = $"{msg.RunId}:{msg.CompletedAt:O}";

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = "AI trade recommendations are ready",
                Body = $"Recommendation batch ({msg.TriggerType}) completed with {msg.SymbolCount} symbol(s).",
                Category = "AiRecommendations",
                Severity = "info",
                SourceEvent = msg.EventType,
                SourceCorrelationId = correlationId,
                Variables = NotificationDeepLinkBuilder.ForRecommendationRun(msg.RunId)
            },
            context.CancellationToken);
    }
}
