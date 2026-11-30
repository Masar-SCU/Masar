namespace Masar.Infrastructure.Email;

public class EmailOptions
{
    public const string SectionName = "Email";

    public const string ConsoleProvider = "Console";
    public const string BrevoProvider = "Brevo";

    /// <summary>"Console" (logs links, Development only) or "Brevo" (OD-9).</summary>
    public string Provider { get; set; } = ConsoleProvider;

    /// <summary>Provider API key. Secret: set via user-secrets or the <c>Email__ApiKey</c> env var.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Verified sender address on the provider account.</summary>
    public string? FromAddress { get; set; }

    public string FromName { get; set; } = "Masar";

    /// <summary>Frontend origin used to build links, e.g. <c>https://masar.app</c>.</summary>
    public string AppBaseUrl { get; set; } = "http://localhost:5173";

    public bool IsBrevo => string.Equals(Provider, BrevoProvider, StringComparison.OrdinalIgnoreCase);
}
