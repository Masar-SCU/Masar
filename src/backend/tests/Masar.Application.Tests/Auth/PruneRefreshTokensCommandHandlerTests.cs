using FluentAssertions;
using Masar.Application.Auth.Commands.PruneRefreshTokens;
using Masar.Application.Common.Interfaces;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class PruneRefreshTokensCommandHandlerTests
{
    [Fact]
    public async Task Handle_DeletesInBatchesUntilOneComesBackShort()
    {
        const int batch = PruneRefreshTokensCommandHandler.BatchSize;
        var users = Substitute.For<IUserRepository>();
        users.DeleteRefreshTokensExpiredBeforeAsync(TestClock.Now, batch, Arg.Any<CancellationToken>())
            .Returns(batch, batch, 7);
        var handler = new PruneRefreshTokensCommandHandler(users, TestClock.At(TestClock.Now));

        var pruned = await handler.Handle(new PruneRefreshTokensCommand(), CancellationToken.None);

        pruned.Should().Be(2 * batch + 7);
        await users.Received(3).DeleteRefreshTokensExpiredBeforeAsync(
            TestClock.Now, batch, Arg.Any<CancellationToken>());
    }
}
