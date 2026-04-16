using NotificationService.Api.Services;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NotificationRateLimitServiceTests
{
    [Fact]
    public async Task AllowAsync_BlocksImmediateDuplicateAndAllowsLater()
    {
        var sut = new NotificationRateLimitService();
        var first = await sut.AllowAsync("User", "u1", "email", CancellationToken.None);
        var second = await sut.AllowAsync("User", "u1", "email", CancellationToken.None);
        await Task.Delay(1100);
        var third = await sut.AllowAsync("User", "u1", "email", CancellationToken.None);

        Assert.True(first);
        Assert.False(second);
        Assert.True(third);
    }
}
