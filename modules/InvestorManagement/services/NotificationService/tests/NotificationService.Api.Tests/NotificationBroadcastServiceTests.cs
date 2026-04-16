using NotificationService.Api.Contracts;
using NotificationService.Api.Services;
using BroadcastOptions = NotificationService.Api.Options.BroadcastOptions;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NotificationBroadcastServiceTests
{
    [Fact]
    public async Task Target_all_uses_AllUserRoles_from_options()
    {
        var ingestion = new FakeIngestion();
        var options = Microsoft.Extensions.Options.Options.Create(new BroadcastOptions { AllUserRoles = ["Investor", "Admin"] });
        var sut = new NotificationBroadcastService(ingestion, options);

        var req = new NotificationBroadcastRequest
        {
            Target = "all",
            Title = "Hello",
            Body = "World",
            Category = "Broadcast",
            Severity = "Info"
        };

        var result = await sut.BroadcastAsync(req, "operator-sub", CancellationToken.None);

        Assert.Equal(2, result.RecipientsWritten);
        Assert.Single(ingestion.RoleBatches);
        Assert.Equal(new[] { "Admin", "Investor" }, ingestion.RoleBatches[0].OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Equal(NotificationBroadcastService.SourceEvent, ingestion.LastSourceEvent);
    }

    [Fact]
    public async Task Target_roles_uses_request_role_names()
    {
        var ingestion = new FakeIngestion();
        var options = Microsoft.Extensions.Options.Options.Create(new BroadcastOptions());
        var sut = new NotificationBroadcastService(ingestion, options);

        var req = new NotificationBroadcastRequest
        {
            Target = "roles",
            RoleNames = ["Backoffice", "backoffice", " FinanceSpecialist "],
            Title = "T",
            Body = "B",
            Category = "C",
            Severity = "Warning"
        };

        var result = await sut.BroadcastAsync(req, "op", CancellationToken.None);

        Assert.Equal(2, result.RecipientsWritten);
        Assert.Single(ingestion.RoleBatches);
        var keys = ingestion.RoleBatches[0].OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray();
        Assert.Equal(new[] { "Backoffice", "FinanceSpecialist" }, keys);
    }

    [Fact]
    public async Task Target_user_calls_StoreForUserAsync()
    {
        var ingestion = new FakeIngestion();
        var options = Microsoft.Extensions.Options.Options.Create(new BroadcastOptions());
        var sut = new NotificationBroadcastService(ingestion, options);
        var uid = Guid.NewGuid();

        var req = new NotificationBroadcastRequest
        {
            Target = "user",
            UserId = uid,
            Title = "T",
            Body = "B",
            Category = "C",
            Severity = "Info"
        };

        var result = await sut.BroadcastAsync(req, "op", CancellationToken.None);

        Assert.Equal(1, result.RecipientsWritten);
        Assert.Equal(uid, ingestion.UserId);
    }

    [Fact]
    public async Task Target_roles_empty_throws()
    {
        var sut = new NotificationBroadcastService(
            new FakeIngestion(),
            Microsoft.Extensions.Options.Options.Create(new BroadcastOptions()));
        var req = new NotificationBroadcastRequest
        {
            Target = "roles",
            RoleNames = [],
            Title = "T",
            Body = "B",
            Category = "C",
            Severity = "Info"
        };

        await Assert.ThrowsAsync<BroadcastValidationException>(() =>
            sut.BroadcastAsync(req, "op", CancellationToken.None));
    }

    [Fact]
    public async Task Target_all_empty_config_throws()
    {
        var sut = new NotificationBroadcastService(
            new FakeIngestion(),
            Microsoft.Extensions.Options.Options.Create(new BroadcastOptions { AllUserRoles = [] }));

        var req = new NotificationBroadcastRequest
        {
            Target = "all",
            Title = "T",
            Body = "B",
            Category = "C",
            Severity = "Info"
        };

        await Assert.ThrowsAsync<BroadcastValidationException>(() =>
            sut.BroadcastAsync(req, "op", CancellationToken.None));
    }

    private sealed class FakeIngestion : INotificationIngestionService
    {
        public List<string[]> RoleBatches { get; } = [];
        public string? LastSourceEvent { get; private set; }
        public Guid? UserId { get; private set; }

        public Task StoreAsync(NotificationService.Api.Infrastructure.NotificationCreateModel model, CancellationToken ct)
            => Task.CompletedTask;

        public Task StoreForUserAsync(
            Guid userId,
            string title,
            string body,
            string category,
            string severity,
            string sourceEvent,
            string sourceCorrelationId,
            DateTimeOffset createdAt,
            CancellationToken ct)
        {
            UserId = userId;
            LastSourceEvent = sourceEvent;
            return Task.CompletedTask;
        }

        public Task StoreForRolesAsync(
            IEnumerable<string> roles,
            string title,
            string body,
            string category,
            string severity,
            string sourceEvent,
            string sourceCorrelationId,
            DateTimeOffset createdAt,
            CancellationToken ct)
        {
            RoleBatches.Add(roles.ToArray());
            LastSourceEvent = sourceEvent;
            return Task.CompletedTask;
        }
    }
}
