using MassTransit;
using NotificationService.Api.Contracts;
using NotificationService.Api.Services;

namespace NotificationService.Api.Consumers;

public sealed class PaymentDepositConfirmedConsumer : IConsumer<PaymentDepositConfirmedEvent>
{
    private readonly INotificationIngestionService _ingestion;
    private readonly ILogger<PaymentDepositConfirmedConsumer> _logger;
    private static readonly string[] FinanceRoles = ["FinanceSpecialist", "Backoffice", "Admin"];

    public PaymentDepositConfirmedConsumer(
        INotificationIngestionService ingestion,
        ILogger<PaymentDepositConfirmedConsumer> logger)
    {
        _ingestion = ingestion;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentDepositConfirmedEvent> context)
    {
        var msg = context.Message;
        _logger.LogInformation("Payment confirmed: TransactionId={TransactionId} InvestorId={InvestorId} Amount={Amount}",
            msg.TransactionId, msg.InvestorId, msg.Amount);

        var occurredAt = msg.OccurredAtUtc == default ? DateTime.UtcNow : msg.OccurredAtUtc;
        var occurredAtOffset = new DateTimeOffset(DateTime.SpecifyKind(occurredAt, DateTimeKind.Utc));
        var correlationId = msg.TransactionId.ToString("N");

        await _ingestion.StoreForUserAsync(
            msg.InvestorId,
            title: "Deposit completed",
            body: $"Your deposit of {msg.Amount:n0} {msg.Currency} has been confirmed.",
            category: "Payment",
            severity: "info",
            sourceEvent: "payments.deposit.confirmed",
            sourceCorrelationId: correlationId,
            createdAt: occurredAtOffset,
            context.CancellationToken);

        await _ingestion.StoreForRolesAsync(
            FinanceRoles,
            title: "Investor deposit confirmed",
            body: $"Deposit {msg.TransactionId} for investor {msg.InvestorId} was confirmed.",
            category: "Payment",
            severity: "info",
            sourceEvent: "payments.deposit.confirmed.admin",
            sourceCorrelationId: correlationId,
            createdAt: occurredAtOffset,
            context.CancellationToken);
    }
}
