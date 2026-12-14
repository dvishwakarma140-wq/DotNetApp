using DotNetApp.Application.Abstractions;
using DotNetApp.Application.Services;
using DotNetApp.Domain.Entities;
using Moq;
using Xunit;

namespace DotNetApp.Application.Tests;

public sealed class UserManagementTests
{
    [Fact]
    public async Task AdminDeactivationMarksUserInactiveWithoutDeletingIt()
    {
        var store = new Mock<IAuthStore>();
        var transaction = new Mock<IApplicationTransaction>();
        transaction.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        store.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transaction.Object);
        var user = new User("member@example.com", "Member", "password-hash");
        store.Setup(x => x.FindUserByIdAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        store.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var clock = new Mock<ISystemClock>();
        var now = new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);
        clock.SetupGet(x => x.UtcNow).Returns(now);
        var users = new UserManagementService(store.Object, Mock.Of<IPasswordCredentialService>(), clock.Object);

        var result = await users.DeactivateAsync(user.Id, CancellationToken.None);

        Assert.True(result);
        Assert.False(user.IsActive);
        store.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
