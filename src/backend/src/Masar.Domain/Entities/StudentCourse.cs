namespace Masar.Domain.Entities;

/// <summary>A course the student says they have completed (US-11).</summary>
public class StudentCourse
{
    public Guid ProfileId { get; private set; }
    public int CourseId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private StudentCourse() { } // EF Core

    public static StudentCourse Create(Guid profileId, int courseId, DateTimeOffset now) =>
        new() { ProfileId = profileId, CourseId = courseId, CreatedAt = now };
}
