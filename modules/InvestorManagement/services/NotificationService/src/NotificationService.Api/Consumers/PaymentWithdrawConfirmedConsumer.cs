using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts.Events;

namespace NotificationService.Api.Consumers;

public sealed class PaymentWithdrawConfirmedConsumer : IConsumer<PaymentWithdrawConfirmedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;

    public PaymentWithdrawConfirmedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
    }

    public async Task Consume(ConsumeContext<PaymentWithdrawConfirmedEvent> context)
    {
        var msg = context.Message;
        var correlationId = msg.TransactionId.ToString("N");

        await _orchestrator.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = msg.InvestorId.ToString(),
            Channels = [NotificationChannel.InApp],
            Title = "Withdrawal completed",
            Body = $"Your withdrawal of {msg.Amount:n0} {msg.Currency} has been confirmed.",
            Category = "Payment",
            Severity = "info",
            SourceEvent = "payments.withdraw.confirmed",
            SourceCorrelationId = correlationId
        }, context.CancellationToken);

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = "Investor withdrawal confirmed",
                Body = $"Withdrawal {msg.TransactionId} for investor {msg.InvestorId} was confirmed.",
                Category = "Payment",
                Severity = "info",
                SourceEvent = "payments.withdraw.confirmed.admin",
                SourceCorrelationId = correlationId
            },
            context.CancellationToken);
    }
}
