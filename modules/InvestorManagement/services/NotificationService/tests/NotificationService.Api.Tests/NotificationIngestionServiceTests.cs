using NotificationService.Api.Infrastructure;
using NotificationService.Api.Services;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NotificationIngestionServiceTests
{
    [Fact]
    public async Task StoreForRoles_DeduplicatesAndNormalizesKeys()
    {
        var repo = new FakeNotificationRepository();
        var sut = new NotificationIngestionService(repo);

        await sut.StoreForRolesAsync(
            [" Admin ", "admin", "Backoffice"],
            "Title",
            "Body",
            "General",
            "info",
            "evt",
            "cid",
            DateTimeOffset.UtcNow,
            CancellationToken.None);

        Assert.Equal(2, repo.Upserts.Count);
        Assert.Contains(repo.Upserts, x => x.RecipientType == NotificationRecipientType.Role && x.RecipientKey == "admin");
        Assert.Contains(repo.Upserts, x => x.RecipientType == NotificationRecipientType.Role && x.RecipientKey == "backoffice");
    }

    private sealed class FakeNotificationRepository : INotificationRepository
    {
        public List<NotificationCreateModel> Upserts { get; } = [];

        public Task UpsertAsync(NotificationCreateModel model, CancellationToken ct)
        {
            Upserts.Add(model);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NotificationReadModel>> GetForUserAsync(Guid userId, IReadOnlyCollection<string> roles, bool unreadOnly, int limit, int offset, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<NotificationReadModel>>([]);

        public Task<int> GetUnreadCountAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
            => Task.FromResult(0);

        public Task<bool> MarkReadAsync(Guid notificationId, Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
            => Task.FromResult(false);

        public Task<int> MarkAllReadAsync(Guid userId, IReadOnlyCollection<string> roles, CancellationToken ct)
            => Task.FromResult(0);
    }
}
