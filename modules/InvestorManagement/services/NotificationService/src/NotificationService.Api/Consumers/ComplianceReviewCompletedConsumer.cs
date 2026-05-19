using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Consumers;

public sealed class ComplianceReviewCompletedConsumer : IConsumer<ComplianceReviewCompletedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public ComplianceReviewCompletedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<ComplianceReviewCompletedEvent> context)
    {
        var msg = context.Message;
        var correlationId = $"{msg.BreachId:N}:{msg.Action}";

        if (msg.InvestorId != Guid.Empty)
        {
            await _orchestrator.EnqueueAsync(new SendNotificationCommand
            {
                RecipientType = NotificationRecipientType.User,
                RecipientKey = msg.InvestorId.ToString(),
                Channels = [NotificationChannel.InApp],
                Title = "Compliance review update",
                Body = $"A compliance review was {msg.Action}.{FormatNote(msg.Note)}",
                Category = "Compliance",
                Severity = msg.Action.Equals("rejected", StringComparison.OrdinalIgnoreCase) ? "warning" : "info",
                SourceEvent = "compliance.review.completed",
                SourceCorrelationId = correlationId
            }, context.CancellationToken);
        }

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = "Compliance breach reviewed",
                Body = $"Breach {msg.BreachId:D} was {msg.Action}.{FormatNote(msg.Note)}",
                Category = "Compliance",
                Severity = "info",
                SourceEvent = "compliance.review.completed.admin",
                SourceCorrelationId = correlationId
            },
            context.CancellationToken);
    }

    private static string FormatNote(string? note) =>
        string.IsNullOrWhiteSpace(note) ? "" : $" Note: {note.Trim()}";
}
