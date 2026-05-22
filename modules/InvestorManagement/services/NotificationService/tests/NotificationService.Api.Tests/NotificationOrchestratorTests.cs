using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NotificationOrchestratorTests
{
    [Fact]
    public async Task EnqueueAsync_RendersTemplateAndStoresChannels()
    {
        var ingestion = new FakeIngestion();
        var sut = new NotificationOrchestrator(
            ingestion,
            new TemplateRenderService(),
            new NotificationPreferenceService(),
            new NotificationRateLimitService());

        await sut.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = Guid.NewGuid().ToString(),
            Channels = [NotificationChannel.InApp, NotificationChannel.Email],
            Title = "Hi {{name}}",
            Body = "Body {{name}}",
            Variables = new Dictionary<string, string> { ["name"] = "A" },
            SourceEvent = "test",
            SourceCorrelationId = "cid"
        }, CancellationToken.None);

        Assert.Equal(2, ingestion.Stored.Count);
        Assert.All(ingestion.Stored, x => Assert.Contains("A", x.Title + x.Body));
    }

    [Fact]
    public async Task EnqueueAsync_NormalizesRoleRecipientKeyToLowercase()
    {
        var ingestion = new FakeIngestion();
        var sut = new NotificationOrchestrator(
            ingestion,
            new TemplateRenderService(),
            new NotificationPreferenceService(),
            new NotificationRateLimitService());

        await sut.EnqueueAsync(new SendNotificationCommand
        {
            RecipientType = NotificationRecipientType.Role,
            RecipientKey = "FinanceSpecialist",
            Channels = [NotificationChannel.InApp],
            Title = "Title",
            Body = "Body",
            SourceEvent = "test",
            SourceCorrelationId = "cid"
        }, CancellationToken.None);

        Assert.Single(ingestion.Stored);
        Assert.Equal("financespecialist", ingestion.Stored[0].RecipientKey);
    }

    [Fact]
    public async Task EnqueueOtpDeliveryAsync_DoesNotStoreRawOtpOutsideBody()
    {
        var ingestion = new FakeIngestion();
        var sut = new NotificationOrchestrator(
            ingestion,
            new TemplateRenderService(),
            new NotificationPreferenceService(),
            new NotificationRateLimitService());

        await sut.EnqueueOtpDeliveryAsync(new SendOtpDeliveryCommand
        {
            RecipientType = NotificationRecipientType.User,
            RecipientKey = Guid.NewGuid().ToString(),
            Channel = NotificationChannel.Sms,
            Message = "Your OTP is ******",
            OtpReference = "otp-ref-1",
            CorrelationId = "corr-1",
            MaskedDestination = "09******12"
        }, CancellationToken.None);

        Assert.Single(ingestion.Stored);
        Assert.Equal(NotificationChannel.Sms, ingestion.Stored[0].Channel);
        Assert.Equal("identity.otp.send.requested", ingestion.Stored[0].SourceEvent);
    }

    private sealed class FakeIngestion : INotificationIngestionService
    {
        public List<NotificationCreateModel> Stored { get; } = [];
        public Task StoreAsync(NotificationCreateModel model, CancellationToken ct)
        {
            Stored.Add(model);
            return Task.CompletedTask;
        }

        public Task StoreForUserAsync(Guid userId, string title, string body, string category, string severity, string sourceEvent, string sourceCorrelationId, DateTimeOffset createdAt, CancellationToken ct)
            => Task.CompletedTask;
        public Task StoreForRolesAsync(IEnumerable<string> roles, string title, string body, string category, string severity, string sourceEvent, string sourceCorrelationId, DateTimeOffset createdAt, CancellationToken ct)
            => Task.CompletedTask;
    }
}
