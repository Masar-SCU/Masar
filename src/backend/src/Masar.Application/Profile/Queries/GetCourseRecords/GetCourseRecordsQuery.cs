using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Profile.Queries.GetCourseRecords;

public record GetCourseRecordsQuery(Guid UserId) : IRequest<IReadOnlyList<CourseRecordDto>>;

public class GetCourseRecordsQueryHandler(IStudentProfileRepository profiles, ICatalogueReader catalogue)
    : IRequestHandler<GetCourseRecordsQuery, IReadOnlyList<CourseRecordDto>>
{
    public async Task<IReadOnlyList<CourseRecordDto>> Handle(GetCourseRecordsQuery request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var records = await profiles.GetCoursesAsync(profile.Id, ct);
        var courses = await catalogue.GetCoursesAsync(records.Select(r => r.CourseId), ct);
        return records.ToDtos(courses);
    }
}
