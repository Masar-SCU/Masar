namespace Masar.Application.Profile;

/// <summary>
/// The fixed interest list students pick from (US-01 AC2). The codes mirror
/// the eight interest areas of the career assessment (seed
/// assessment-questions.v1.json, int-*), so both describe the same domains.
/// </summary>
public static class InterestCatalogue
{
    public static readonly IReadOnlyList<string> Codes =
    [
        "web",
        "mobile",
        "backend",
        "data",
        "ai",
        "security",
        "cloud",
        "design",
    ];

    public static bool Contains(string? code) =>
        code is not null && Codes.Contains(code.Trim().ToLowerInvariant());
}
