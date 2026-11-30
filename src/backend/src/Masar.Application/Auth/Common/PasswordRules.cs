using FluentValidation;

namespace Masar.Application.Auth.Common;

public static class PasswordRules
{
    /// <summary>
    /// NFR-06 style rules shared by every endpoint that sets a password: long
    /// enough to resist brute force, without character-class gymnastics that
    /// just push people toward "Password1!".
    /// </summary>
    public static IRuleBuilderOptions<T, string> ValidNewPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(8).MaximumLength(128);
}
