using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Masar.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Persistence.Repositories;

public class AssessmentRepository(MasarDbContext context) : IAssessmentRepository
{
    public Task<AssessmentAttempt?> GetInProgressAsync(Guid profileId, CancellationToken ct = default) =>
        context.AssessmentAttempts
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.ProfileId == profileId && a.Status == AssessmentAttemptStatus.InProgress, ct);

    public Task<AssessmentAttempt?> GetOwnedAsync(Guid attemptId, Guid profileId, CancellationToken ct = default) =>
        context.AssessmentAttempts
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.ProfileId == profileId, ct);

    public void Add(AssessmentAttempt attempt) => context.AssessmentAttempts.Add(attempt);

    public void TrackNewAnswer(AssessmentAnswer answer) => context.AssessmentAnswers.Add(answer);

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(AssessmentAttemptConfiguration.OneInProgressIndex))
        {
            throw new ConflictException("An assessment is already in progress.");
        }
    }
}
