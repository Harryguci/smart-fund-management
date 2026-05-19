using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;

namespace NotificationService.Api.Services;

internal static class FinanceStaffNotificationEnqueue
{
    public static async Task EnqueueForFinanceStaffAsync(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver,
        SendNotificationCommand template,
        CancellationToken ct)
    {
        foreach (var role in roleResolver.GetFinanceStaffRoles())
        {
            await orchestrator.EnqueueAsync(new SendNotificationCommand
            {
                RecipientType = NotificationRecipientType.Role,
                RecipientKey = role,
                Channels = template.Channels,
                Title = template.Title,
                Body = template.Body,
                Category = template.Category,
                Severity = template.Severity,
                SourceEvent = template.SourceEvent,
                SourceCorrelationId = template.SourceCorrelationId,
                TemplateKey = template.TemplateKey,
                Variables = template.Variables
            }, ct);
        }
    }
}
