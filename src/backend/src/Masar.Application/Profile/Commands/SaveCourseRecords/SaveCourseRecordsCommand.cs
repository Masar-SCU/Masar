using FluentValidation;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using MediatR;
using ValidationException = Masar.Application.Common.Exceptions.ValidationException;

namespace Masar.Application.Profile.Commands.SaveCourseRecords;

/// <summary>
/// Records completed courses (US-01 AC4). <paramref name="ReplaceAll"/> is the
/// PUT (courses not listed are removed); otherwise it is the PATCH, which only adds.
/// </summary>
public record SaveCourseRecordsCommand(Guid UserId, IReadOnlyList<CourseRecordInput>? Courses, bool ReplaceAll)
    : IRequest<IReadOnlyList<CourseRecordDto>>;

public class SaveCourseRecordsCommandValidator : AbstractValidator<SaveCourseRecordsCommand>
{
    public const int MaxCourses = 100;

    public SaveCourseRecordsCommandValidator()
    {
        RuleFor(x => x.Courses)
            .NotNull()
            .Must(courses => courses!.Count <= MaxCourses)
            .WithMessage($"At most {MaxCourses} courses per request.")
            .Must(courses => courses!.Where(c => c is not null).Select(c => c.CourseId).Distinct().Count()
                == courses!.Count(c => c is not null))
            .WithMessage("Each course may appear only once.");

        RuleForEach(x => x.Courses).NotNull().ChildRules(course =>
            course.RuleFor(c => c.CourseId).GreaterThan(0));
    }
}

public class SaveCourseRecordsCommandHandler(
    IStudentProfileRepository profiles,
    ICatalogueReader catalogue,
    TimeProvider clock) : IRequestHandler<SaveCourseRecordsCommand, IReadOnlyList<CourseRecordDto>>
{
    public async Task<IReadOnlyList<CourseRecordDto>> Handle(SaveCourseRecordsCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var wanted = request.Courses!.Select(c => c.CourseId).ToList();
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var existing = (await profiles.GetCoursesAsync(profile.Id, ct)).ToDictionary(c => c.CourseId);
        var courses = await catalogue.GetCoursesAsync(wanted.Concat(existing.Keys), ct);

        var unknown = wanted
            .Select((courseId, index) => (courseId, index))
            .Where(x => !courses.ContainsKey(x.courseId))
            .Select(x => new ErrorDetail($"courses[{x.index}].courseId", "Unknown course."))
            .ToList();
        if (unknown.Count > 0)
        {
            throw new ValidationException(unknown);
        }

        var result = new Dictionary<int, StudentCourse>(existing);
        foreach (var courseId in wanted.Where(id => !existing.ContainsKey(id)))
        {
            var record = StudentCourse.Create(profile.Id, courseId, now);
            profiles.AddCourse(record);
            result[courseId] = record;
        }

        if (request.ReplaceAll)
        {
            var keep = wanted.ToHashSet();
            foreach (var stale in existing.Values.Where(c => !keep.Contains(c.CourseId)))
            {
                profiles.RemoveCourse(stale);
                result.Remove(stale.CourseId);
            }
        }

        await profiles.SaveChangesAsync(ct);
        return result.Values.ToDtos(courses);
    }
}
