using FluentAssertions;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class PasswordConfirmationGuardTests
{
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly TimeProvider _clock = TestClock.At(TestClock.Now);
    private readonly PasswordConfirmationGuard _guard;
    private readonly User _user = NewUser();

    public PasswordConfirmationGuardTests()
    {
        _hasher.Verify("right", "hash").Returns(true);
        _guard = new PasswordConfirmationGuard(_hasher, _clock);
    }

    [Fact]
    public void Verify_AfterFiveWrongPasswords_RefusesEvenTheRightOneWithoutCheckingIt()
    {
        Fail(5);
        _clock.GetUtcNow().Returns(TestClock.Now.AddMinutes(5));
        _hasher.ClearReceivedCalls();

        var act = () => _guard.Verify(_user, "right");

        act.Should().Throw<RateLimitedException>().Which.RetryAfter.Should().Be(TimeSpan.FromMinutes(10));
        _hasher.DidNotReceive().Verify(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public void Verify_CorrectPasswords_DoNotCountButDoNotForgiveWrongOnes()
    {
        Fail(4);
        for (var i = 0; i < 10; i++)
        {
            _guard.Verify(_user, "right").Should().BeTrue();
        }
        Fail(1);

        FluentActions.Invoking(() => _guard.Verify(_user, "right")).Should().Throw<RateLimitedException>();
    }

    [Fact]
    public void Verify_WhenTheWindowEnds_AllowsAttemptsAgain()
    {
        Fail(5);
        _clock.GetUtcNow().Returns(TestClock.Now + PasswordConfirmationGuard.Window);

        _guard.Verify(_user, "right").Should().BeTrue();
    }

    [Fact]
    public void Verify_CountsEachUserSeparately()
    {
        Fail(5);

        _guard.Verify(NewUser(), "right").Should().BeTrue();
    }

    [Fact]
    public async Task Verify_ParallelGuesses_CannotExceedTheLimit()
    {
        var verifications = 0;
        _hasher.Verify("wrong", "hash").Returns(_ =>
        {
            Interlocked.Increment(ref verifications);
            Thread.Sleep(20);
            return false;
        });

        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() =>
        {
            try { _guard.Verify(_user, "wrong"); }
            catch (RateLimitedException) { }
        })));

        verifications.Should().Be(PasswordConfirmationGuard.MaxFailures);
    }

    private void Fail(int times)
    {
        for (var i = 0; i < times; i++)
        {
            _guard.Verify(_user, "wrong").Should().BeFalse();
        }
    }

    private static User NewUser() =>
        User.Register("a@b.com", "hash", "v", TestClock.Now.AddDays(1), TestClock.Now);
}
