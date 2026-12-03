namespace Masar.Domain.Entities;

/// <summary>An interest the student picked from the fixed onboarding list.</summary>
public class StudentInterest
{
    public const int CodeMaxLength = 64;

    public Guid ProfileId { get; private set; }
    public string Interest { get; private set; } = default!;
    public DateTimeOffset CreatedAt { get; private set; }

    private StudentInterest() { } // EF Core

    public static StudentInterest Create(Guid profileId, string interest, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(interest) || interest.Trim().Length > CodeMaxLength)
        {
            throw new ArgumentException($"Interest must be 1–{CodeMaxLength} characters.", nameof(interest));
        }

        return new StudentInterest
        {
            ProfileId = profileId,
            Interest = interest.Trim().ToLowerInvariant(),
            CreatedAt = now,
        };
    }
}
