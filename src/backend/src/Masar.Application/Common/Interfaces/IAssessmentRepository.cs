using Masar.Domain.Entities;

namespace Masar.Application.Common.Interfaces;

public interface IAssessmentRepository
{
    /// <summary>The profile's in-progress attempt with its answers, if any.</summary>
    Task<AssessmentAttempt?> GetInProgressAsync(Guid profileId, CancellationToken ct = default);

    /// <summary>
    /// The attempt with its answers, only if it belongs to
    /// <paramref name="profileId"/>. Another student's attempt is indistinguishable
    /// from a missing one.
    /// </summary>
    Task<AssessmentAttempt?> GetOwnedAsync(Guid attemptId, Guid profileId, CancellationToken ct = default);

    void Add(AssessmentAttempt attempt);

    /// <summary>
    /// Marks an answer added to an already-saved attempt as new. Its id is set
    /// client-side, so without this it would be saved as an update.
    /// </summary>
    void TrackNewAnswer(AssessmentAnswer answer);

    /// <summary>
    /// Commits pending changes. Throws ConflictException if a second
    /// in-progress attempt would be created for the same profile.
    /// </summary>
    Task SaveChangesAsync(CancellationToken ct = default);
}
