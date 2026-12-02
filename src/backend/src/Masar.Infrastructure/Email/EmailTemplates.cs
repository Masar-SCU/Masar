using System.Net;

namespace Masar.Infrastructure.Email;

public record EmailMessage(string Subject, string HtmlBody, string TextBody);

/// <summary>Plain transactional templates. Links point at frontend routes, which call the API.</summary>
public static class EmailTemplates
{
    public static string VerificationLink(string appBaseUrl, string token) =>
        $"{appBaseUrl.TrimEnd('/')}/verify-email?token={Uri.EscapeDataString(token)}";

    public static string PasswordResetLink(string appBaseUrl, string token) =>
        $"{appBaseUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";

    public static EmailMessage Verification(string link) => Build(
        subject: "Verify your Masar email address",
        intro: "Welcome to Masar! Confirm your email address to activate your account.",
        action: "Verify email",
        link: link,
        footer: "This link expires in 24 hours. If you did not create a Masar account, you can ignore this email.");

    public static EmailMessage PasswordReset(string link) => Build(
        subject: "Reset your Masar password",
        intro: "We received a request to reset the password for your Masar account.",
        action: "Reset password",
        link: link,
        footer: "This link expires in 1 hour and can be used once. If you did not request a reset, you can ignore this email; your password will not change.");

    private static EmailMessage Build(string subject, string intro, string action, string link, string footer)
    {
        var href = WebUtility.HtmlEncode(link);
        var html = $"""
            <!doctype html>
            <html lang="en">
            <body style="font-family: Arial, sans-serif; line-height: 1.5; color: #1f2937;">
              <p>{WebUtility.HtmlEncode(intro)}</p>
              <p><a href="{href}" style="display: inline-block; padding: 10px 18px; background: #0f766e; color: #ffffff; text-decoration: none; border-radius: 6px;">{WebUtility.HtmlEncode(action)}</a></p>
              <p>Or paste this link into your browser:<br><a href="{href}">{href}</a></p>
              <p style="color: #6b7280; font-size: 13px;">{WebUtility.HtmlEncode(footer)}</p>
            </body>
            </html>
            """;
        var text = $"{intro}\n\n{action}: {link}\n\n{footer}\n";
        return new EmailMessage(subject, html, text);
    }
}
