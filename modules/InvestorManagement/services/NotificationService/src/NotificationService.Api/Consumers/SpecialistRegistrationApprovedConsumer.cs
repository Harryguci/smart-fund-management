using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
namespace NotificationService.Api.Consumers;

public sealed class SpecialistRegistrationApprovedConsumer : IConsumer<SpecialistRegistrationApprovedIntegrationEvent>
{
    private readonly INotificationOrchestrator _orchestrator;

    public SpecialistRegistrationApprovedConsumer(INotificationOrchestrator orchestrator)
    {
        _orchestrator = orchestrator;
    }

    public async Task Consume(ConsumeContext<SpecialistRegistrationApprovedIntegrationEvent> context)
    {
        var msg = context.Message;
        var correlationId = msg.RequestId.ToString("N");

        await _orchestrator.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = msg.UserId.ToString(),
            Channels = [NotificationChannel.InApp],
            Title = "Specialist registration approved",
            Body = "Your specialist account has been approved. You can now sign in to the admin console.",
            Category = "Identity",
            Severity = "info",
            SourceEvent = "specialist.registration.approved",
            SourceCorrelationId = correlationId
        }, context.CancellationToken);
    }
}
