using System.Text;
using FluentValidation;

namespace Masar.Application.Auth.Common;

public static class PasswordRules
{
    /// <summary>
    /// BCrypt ignores everything past this many bytes, so a longer password
    /// would verify against any other password sharing its first 72 bytes.
    /// </summary>
    public const int MaxNewPasswordBytes = 72;

    /// <summary>Input size limit only; matches the cap that applied when setting a password before.</summary>
    public const int MaxExistingPasswordLength = 128;

    /// <summary>
    /// NFR-06 style rules shared by every endpoint that sets a password: long
    /// enough to resist brute force, without character-class gymnastics that
    /// just push people toward "Password1!".
    /// </summary>
    public static IRuleBuilderOptions<T, string> ValidNewPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .MinimumLength(8)
            .Must(password => password is null || Encoding.UTF8.GetByteCount(password) <= MaxNewPasswordBytes)
            .WithMessage("Password is too long. Use at most 72 English characters or 36 Arabic characters.");

    /// <summary>For endpoints that check a password the user already has.</summary>
    public static IRuleBuilderOptions<T, string> ExistingPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(MaxExistingPasswordLength);
}
