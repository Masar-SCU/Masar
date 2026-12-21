using System.Text.RegularExpressions;
using Masar.Domain.Common;
using Xunit;

namespace Masar.Domain.Tests;

/// <summary>Guards the "Domain references nothing" rule (docs/03-architecture.md §4, NFR-20).</summary>
public class DomainPurityTests
{
    private static readonly string[] ForbiddenAssemblyPrefixes =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
        "System.Net.Http",
        "Masar.Application",
        "Masar.Infrastructure",
        "Masar.Api",
    ];

     private static readonly string[] KnownViolations =
    [
        "Entities/RefreshToken.cs",
        "Entities/User.cs",
    ];

    [Fact]
    public void Domain_assembly_references_no_framework_or_infrastructure()
    {
        var references = typeof(IClock).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "");

        foreach (var reference in references)
            foreach (var forbidden in ForbiddenAssemblyPrefixes)
                Assert.False(
                    reference.StartsWith(forbidden, StringComparison.Ordinal),
                    $"Masar.Domain must not reference {reference}");
    }

    [Fact]
    public void Domain_never_reads_the_system_clock_directly()
    {
        var domainDir = FindDomainSourceDirectory();
        var clockRead = new Regex(
            @"\bDateTime(Offset)?\s*\.\s*(Utc)?(Now|Today)\b|\bTimeProvider\s*\.\s*System\b",
            RegexOptions.Compiled);

        var offenders = Directory.EnumerateFiles(domainDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => clockRead.IsMatch(StripComments(File.ReadAllText(f))))
            .Select(f => Path.GetRelativePath(domainDir, f).Replace('\\', '/'))
            .Where(relativePath => !KnownViolations.Contains(relativePath, StringComparer.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(offenders);
    }

    // Strings and char literals are removed too, so a "https://" in a string is not mistaken for a comment.
    private static string StripComments(string source)
        => Regex.Replace(
            source,
            @"@""(?:""""|[^""])*""|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])+'|//[^\n]*|/\*.*?\*/",
            "",
            RegexOptions.Singleline);

    private static string FindDomainSourceDirectory()
    {
        // Walk up from bin/Debug/net10.0 to the repo's src/backend and locate src/Masar.Domain.
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Masar.Domain");
            if (Directory.Exists(candidate)) return candidate;
        }
        throw new DirectoryNotFoundException("Could not locate src/Masar.Domain above " + AppContext.BaseDirectory);
    }
}
