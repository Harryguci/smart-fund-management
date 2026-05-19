using Moq;
using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Options;
using NotificationService.Api.Services;
using Microsoft.Extensions.Options;
using SmartFund.Notification.Contracts.Events;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NavCalculatedNotificationHandlerTests
{
    [Fact]
    public async Task HandleAsync_EnqueuesInAppNotificationForFinanceStaff()
    {
        var orchestrator = new Mock<INotificationOrchestrator>();
        var roleResolver = new Mock<IFinanceStaffRoleResolver>();
        roleResolver.Setup(x => x.GetFinanceStaffRoles()).Returns(["FinanceSpecialist"]);

        var handler = new NavCalculatedNotificationHandler(orchestrator.Object, roleResolver.Object);

        await handler.HandleAsync(new NavCalculatedEvent
        {
            FundId = "FUND-A",
            NavValue = 12.34m,
            CalculationDate = new DateTime(2026, 5, 18),
            Currency = "VND",
            AsOf = DateTimeOffset.UtcNow
        });

        orchestrator.Verify(
            x => x.EnqueueAsync(
                It.Is<SendNotificationCommand>(c =>
                    c.Channels.Contains(NotificationChannel.InApp) &&
                    c.Category == "NavCalculation" &&
                    c.SourceEvent == "fund.nav.calculated"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
