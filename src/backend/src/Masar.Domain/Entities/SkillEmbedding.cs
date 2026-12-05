namespace Masar.Domain.Entities;

/// <summary>
/// A skill's sentence embedding, generated offline at seed time. The model
/// name and version are stored because vectors from different models are not
/// comparable, and mixing them fails silently.
/// </summary>
public class SkillEmbedding
{
    public const int Dimensions = 384; // all-MiniLM-L6-v2

    public int SkillId { get; private set; }
    public float[] Embedding { get; private set; } = [];
    public string ModelName { get; private set; } = default!;
    public string ModelVersion { get; private set; } = default!;
    public DateTimeOffset GeneratedAt { get; private set; }

    private SkillEmbedding() { } // EF Core

    public static SkillEmbedding Create(
        int skillId,
        float[] embedding,
        string modelName,
        string modelVersion,
        DateTimeOffset generatedAt)
    {
        if (embedding.Length != Dimensions)
        {
            throw new ArgumentException($"Embedding must have {Dimensions} dimensions.", nameof(embedding));
        }

        return new SkillEmbedding
        {
            SkillId = skillId,
            Embedding = embedding,
            ModelName = modelName,
            ModelVersion = modelVersion,
            GeneratedAt = generatedAt,
        };
    }
}
