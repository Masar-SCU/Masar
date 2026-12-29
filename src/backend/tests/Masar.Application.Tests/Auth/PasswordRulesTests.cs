using FluentAssertions;
using FluentValidation;
using Masar.Application.Auth.Commands.ChangePassword;
using Masar.Application.Auth.Commands.DeleteAccount;
using Masar.Application.Auth.Commands.Login;
using Masar.Application.Auth.Commands.Register;
using Masar.Application.Auth.Commands.ResetPassword;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class PasswordRulesTests
{
    [Theory]
    [InlineData('a', 72, true)]
    [InlineData('a', 73, false)]
    [InlineData('م', 36, true)]
    [InlineData('م', 37, false)]
    public void NewPassword_IsCappedAt72Utf8Bytes_OnEveryEndpointThatSetsOne(char letter, int count, bool valid)
    {
        var password = new string(letter, count);

        IsValid(new RegisterCommandValidator(), new RegisterCommand("a@b.com", password, 2)).Should().Be(valid);
        IsValid(new ResetPasswordCommandValidator(), new ResetPasswordCommand("token", password)).Should().Be(valid);
        IsValid(new ChangePasswordCommandValidator(), new ChangePasswordCommand(Guid.NewGuid(), "current", password))
            .Should().Be(valid);
    }

    [Fact]
    public void NewPassword_WhenNull_IsAValidationErrorNotAnException()
    {
        IsValid(new ResetPasswordCommandValidator(), new ResetPasswordCommand("token", null!)).Should().BeFalse();
    }

    [Theory]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void ExistingPassword_IsCappedAt128Characters(int count, bool valid)
    {
        var password = new string('م', count);

        IsValid(new LoginCommandValidator(), new LoginCommand("a@b.com", password)).Should().Be(valid);
        IsValid(new DeleteAccountCommandValidator(), new DeleteAccountCommand(Guid.NewGuid(), password))
            .Should().Be(valid);
        IsValid(new ChangePasswordCommandValidator(), new ChangePasswordCommand(Guid.NewGuid(), password, "new-password"))
            .Should().Be(valid);
    }

    [Theory]
    [InlineData(256, true)]
    [InlineData(257, false)]
    public void LoginEmail_IsCappedAt256Characters(int length, bool valid)
    {
        var email = new string('a', length - "@b.com".Length) + "@b.com";

        IsValid(new LoginCommandValidator(), new LoginCommand(email, "password")).Should().Be(valid);
    }

    private static bool IsValid<T>(IValidator<T> validator, T command) => validator.Validate(command).IsValid;
}
