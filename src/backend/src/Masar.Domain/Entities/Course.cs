namespace Masar.Domain.Entities;

/// <summary>A course in the faculty catalogue, keyed by its department code (e.g. CS302).</summary>
public class Course
{
    public int Id { get; private set; }
    public string Code { get; private set; } = default!;
    public const int CodeMaxLength = 16;
    public const int TitleMaxLength = 200;
    public const short MaxCreditHours = 12;

    public string Title { get; private set; } = default!;

    /// <summary>The official Arabic title, as students know the course.</summary>
    public string? TitleAr { get; private set; }
    public short CreditHours { get; private set; }
    public short? AcademicYear { get; private set; }
    public short? Term { get; private set; }
    public bool IsElective { get; private set; }

    private Course() { } // EF Core

    public static Course Create(
        string code,
        string title,
        string? titleAr,
        short creditHours,
        short? academicYear,
        short? term,
        bool isElective)
    {
        var course = new Course
        {
            Code = string.IsNullOrWhiteSpace(code)
                ? throw new ArgumentException("Code is required.", nameof(code))
                : NormalizeCode(code),
        };
        course.Update(title, titleAr, creditHours, academicYear, term, isElective);
        return course;
    }

    public bool Update(
        string title,
        string? titleAr,
        short creditHours,
        short? academicYear,
        short? term,
        bool isElective)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        if (creditHours is < 0 or > MaxCreditHours)
        {
            throw new ArgumentOutOfRangeException(nameof(creditHours), creditHours, "Must be between 0 and 12.");
        }

        if (academicYear is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYear), academicYear, "Must be between 1 and 5.");
        }

        if (term is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(term), term, "Must be 1, 2 or 3 (summer).");
        }

        title = title.Trim();
        titleAr = string.IsNullOrWhiteSpace(titleAr) ? null : titleAr.Trim();
        var changed = Title != title
            || TitleAr != titleAr
            || CreditHours != creditHours
            || AcademicYear != academicYear
            || Term != term
            || IsElective != isElective;

        Title = title;
        TitleAr = titleAr;
        CreditHours = creditHours;
        AcademicYear = academicYear;
        Term = term;
        IsElective = isElective;
        return changed;
    }

    /// <summary>Course codes compare without case or inner spaces: "cs 302" is CS302.</summary>
    public static string NormalizeCode(string code) =>
        string.Concat(code.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
}
