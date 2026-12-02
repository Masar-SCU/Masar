using FluentAssertions;
using Masar.Application.Accounts.Commands.PurgeDeletedAccounts;
using Masar.Application.Common.Interfaces;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Accounts;

public class PurgeDeletedAccountsCommandHandlerTests
{
    [Fact]
    public async Task Handle_DeletesAccountsScheduledThirtyOrMoreDaysAgo()
    {
        var users = Substitute.For<IUserRepository>();
        users.DeleteUsersScheduledForDeletionBeforeAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(2);
        var handler = new PurgeDeletedAccountsCommandHandler(users, TestClock.At(TestClock.Now));

        var purged = await handler.Handle(new PurgeDeletedAccountsCommand(), CancellationToken.None);

        purged.Should().Be(2);
        await users.Received(1).DeleteUsersScheduledForDeletionBeforeAsync(
            TestClock.Now.AddDays(-30), Arg.Any<CancellationToken>());
    }
}
