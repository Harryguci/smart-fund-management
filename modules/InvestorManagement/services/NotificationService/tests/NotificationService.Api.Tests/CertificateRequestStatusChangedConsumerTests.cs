using MassTransit;
using Moq;
using NotificationService.Api.Consumers;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Options;
using NotificationService.Api.Services;
using Microsoft.Extensions.Options;
using SmartFund.Notification.Contracts.Events;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class CertificateRequestStatusChangedConsumerTests
{
    [Fact]
    public async Task Consume_Submitted_NotifiesFinanceRoles()
    {
        var orchestrator = new Mock<INotificationOrchestrator>();
        var roleResolver = new Mock<IFinanceStaffRoleResolver>();
        roleResolver.Setup(x => x.GetFinanceStaffRoles()).Returns(["FinanceSpecialist"]);

        var consumer = new CertificateRequestStatusChangedConsumer(orchestrator.Object, roleResolver.Object);
        var requestId = Guid.NewGuid();

        await consumer.Consume(MockConsumeContext(new CertificateRequestStatusChangedEvent
        {
            RequestId = requestId,
            InvestorId = Guid.NewGuid(),
            FundId = "FUND1",
            Status = "Submitted",
            Type = "Issuance",
            Units = 10,
            Amount = 1000,
            Currency = "VND"
        }));

        orchestrator.Verify(
            x => x.EnqueueAsync(
                It.Is<SendNotificationCommand>(c =>
                    c.RecipientType == NotificationRecipientType.Role &&
                    c.RecipientKey == "FinanceSpecialist" &&
                    c.Channels.Contains(NotificationChannel.InApp) &&
                    c.SourceCorrelationId == $"{requestId:N}:submitted"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Consume_Approved_NotifiesInvestor()
    {
        var orchestrator = new Mock<INotificationOrchestrator>();
        var roleResolver = new Mock<IFinanceStaffRoleResolver>();
        var consumer = new CertificateRequestStatusChangedConsumer(orchestrator.Object, roleResolver.Object);
        var investorId = Guid.NewGuid();
        var requestId = Guid.NewGuid();

        await consumer.Consume(MockConsumeContext(new CertificateRequestStatusChangedEvent
        {
            RequestId = requestId,
            InvestorId = investorId,
            FundId = "FUND1",
            Status = "Approved",
            Type = "Issuance"
        }));

        orchestrator.Verify(
            x => x.EnqueueAsync(
                It.Is<SendNotificationCommand>(c =>
                    c.RecipientType == NotificationRecipientType.User &&
                    c.RecipientKey == investorId.ToString() &&
                    c.Severity == "info"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static ConsumeContext<CertificateRequestStatusChangedEvent> MockConsumeContext(
        CertificateRequestStatusChangedEvent message)
    {
        var context = new Mock<ConsumeContext<CertificateRequestStatusChangedEvent>>();
        context.Setup(x => x.Message).Returns(message);
        context.Setup(x => x.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
