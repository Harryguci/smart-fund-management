using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class PaymentDepositConfirmedConsumer : IConsumer<PaymentDepositConfirmedEvent>
{
    private readonly INotificationOrchestrator _orchestrator;
    private readonly IFinanceStaffRoleResolver _roleResolver;
    private readonly ILogger<PaymentDepositConfirmedConsumer> _logger;

    public PaymentDepositConfirmedConsumer(
        INotificationOrchestrator orchestrator,
        IFinanceStaffRoleResolver roleResolver,
        ILogger<PaymentDepositConfirmedConsumer> logger)
    {
        _orchestrator = orchestrator;
        _roleResolver = roleResolver;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentDepositConfirmedEvent> context)
    {
        var msg = context.Message;
        _logger.LogInformation(
            "Payment confirmed: TransactionId={TransactionId} InvestorId={InvestorId} Amount={Amount}",
            msg.TransactionId,
            msg.InvestorId,
            msg.Amount);

        var correlationId = msg.TransactionId.ToString("N");

        await _orchestrator.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = msg.InvestorId.ToString(),
            Channels = [NotificationChannel.InApp],
            Title = "Deposit completed",
            Body = $"Your deposit of {msg.Amount:n0} {msg.Currency} has been confirmed.",
            Category = "Payment",
            Severity = "info",
            SourceEvent = "payments.deposit.confirmed",
            SourceCorrelationId = correlationId
        }, context.CancellationToken);

        await FinanceStaffNotificationEnqueue.EnqueueForFinanceStaffAsync(
            _orchestrator,
            _roleResolver,
            new SendNotificationCommand
            {
                Channels = [NotificationChannel.InApp],
                Title = "Investor deposit confirmed",
                Body = $"Deposit {msg.TransactionId} for investor {msg.InvestorId} was confirmed.",
                Category = "Payment",
                Severity = "info",
                SourceEvent = "payments.deposit.confirmed.admin",
                SourceCorrelationId = correlationId
            },
            context.CancellationToken);
    }
}
