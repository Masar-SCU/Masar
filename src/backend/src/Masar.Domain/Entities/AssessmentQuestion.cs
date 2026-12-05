using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>One of the 22 canonical Likert items (docs/05-features-mvp.md §5.3).</summary>
public class AssessmentQuestion
{
    public const int CodeMaxLength = 32;
    public const int PromptMaxLength = 300;
    public const int LabelMaxLength = 64;

    public int Id { get; private set; }
    public string Code { get; private set; } = default!;
    public AssessmentCategory Category { get; private set; }
    public string Prompt { get; private set; } = default!;
    public string MinLabel { get; private set; } = default!;
    public string MaxLabel { get; private set; } = default!;
    public short Sequence { get; private set; }
    public bool IsActive { get; private set; }

    private AssessmentQuestion() { } // EF Core

    public static AssessmentQuestion Create(
        string code,
        AssessmentCategory category,
        string prompt,
        string minLabel,
        string maxLabel,
        short sequence)
    {
        var question = new AssessmentQuestion { Code = Required(code, nameof(code)).ToLowerInvariant() };
        question.Update(category, prompt, minLabel, maxLabel, sequence);
        return question;
    }

    /// <summary>Applies catalogue data and reactivates the item. Returns true if anything changed.</summary>
    public bool Update(AssessmentCategory category, string prompt, string minLabel, string maxLabel, short sequence)
    {
        if (sequence < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "Must be positive.");
        }

        prompt = Required(prompt, nameof(prompt));
        minLabel = Required(minLabel, nameof(minLabel));
        maxLabel = Required(maxLabel, nameof(maxLabel));

        var changed = Category != category
            || Prompt != prompt
            || MinLabel != minLabel
            || MaxLabel != maxLabel
            || Sequence != sequence
            || !IsActive;

        Category = category;
        Prompt = prompt;
        MinLabel = minLabel;
        MaxLabel = maxLabel;
        Sequence = sequence;
        IsActive = true;
        return changed;
    }

    public bool Deactivate()
    {
        if (!IsActive)
        {
            return false;
        }

        IsActive = false;
        return true;
    }

    private static string Required(string value, string paramName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Value is required.", paramName)
            : value.Trim();
}
