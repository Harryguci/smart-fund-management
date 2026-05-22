using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NotificationService.Api.Consumers;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class InvestorRegisteredConsumerTests
{
    [Fact]
    public async Task Consume_NotifiesAllFinanceStaffRoles()
    {
        var orchestrator = new Mock<INotificationOrchestrator>();
        var roleResolver = new Mock<IFinanceStaffRoleResolver>();
        roleResolver.Setup(x => x.GetFinanceStaffRoles()).Returns(
            ["FinanceSpecialist", "Backoffice", "Account", "Admin", "admin"]);

        var consumer = new InvestorRegisteredConsumer(
            orchestrator.Object,
            roleResolver.Object,
            NullLogger<InvestorRegisteredConsumer>.Instance);

        var investorId = Guid.NewGuid();
        await consumer.Consume(MockConsumeContext(new InvestorRegisteredIntegrationEvent
        {
            InvestorId = investorId,
            UserId = Guid.NewGuid(),
            FullName = "Jane Doe",
            Email = "jane@example.com",
            CorrelationId = investorId.ToString("N"),
            ActionContext = "pending_review"
        }));

        orchestrator.Verify(
            x => x.EnqueueAsync(
                It.Is<SendNotificationCommand>(c =>
                    c.RecipientType == NotificationRecipientType.Role &&
                    c.SourceEvent == "investor.registered"),
                It.IsAny<CancellationToken>()),
            Times.Exactly(5));
    }

    private static ConsumeContext<InvestorRegisteredIntegrationEvent> MockConsumeContext(
        InvestorRegisteredIntegrationEvent message)
    {
        var context = new Mock<ConsumeContext<InvestorRegisteredIntegrationEvent>>();
        context.Setup(x => x.Message).Returns(message);
        context.Setup(x => x.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
