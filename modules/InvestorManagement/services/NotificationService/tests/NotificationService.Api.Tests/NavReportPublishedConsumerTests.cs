using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NotificationService.Api.Consumers;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Options;
using NotificationService.Api.Services;
using SmartFund.Notification.Contracts.Events;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NavReportPublishedConsumerTests
{
    [Fact]
    public async Task Consume_NotifiesInvestorRoles()
    {
        var orchestrator = new Mock<INotificationOrchestrator>();
        var consumer = new NavReportPublishedConsumer(
            orchestrator.Object,
            Microsoft.Extensions.Options.Options.Create(new BroadcastOptions { AllUserRoles = ["Investor"] }),
            NullLogger<NavReportPublishedConsumer>.Instance);

        var reportId = Guid.NewGuid();
        await consumer.Consume(MockConsumeContext(new NavReportPublishedEvent
        {
            ReportId = reportId,
            FundId = "FUND1",
            FundName = "Alpha Fund",
            ValuationDate = new DateTime(2026, 5, 1),
            PublishedAtUtc = DateTime.UtcNow
        }));

        orchestrator.Verify(
            x => x.EnqueueAsync(
                It.Is<SendNotificationCommand>(c =>
                    c.RecipientType == NotificationRecipientType.Role &&
                    c.RecipientKey == "Investor" &&
                    c.Channels.Contains(NotificationChannel.InApp) &&
                    c.SourceEvent == "fund.nav.report.published" &&
                    c.SourceCorrelationId == reportId.ToString("N")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static ConsumeContext<NavReportPublishedEvent> MockConsumeContext(NavReportPublishedEvent message)
    {
        var context = new Mock<ConsumeContext<NavReportPublishedEvent>>();
        context.Setup(x => x.Message).Returns(message);
        context.Setup(x => x.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
