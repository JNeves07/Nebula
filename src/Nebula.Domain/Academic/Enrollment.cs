using Nebula.Domain.Common;

namespace Nebula.Domain.Academic;

/// <summary>Vínculo de um estudante com uma disciplina, com nota e situação.</summary>
public sealed class Enrollment : Entity
{
    private Enrollment()
    {
    }

    private Enrollment(Guid studentId, Guid courseId)
    {
        StudentId = studentId;
        CourseId = courseId;
    }

    public Guid StudentId { get; private set; }

    public Guid CourseId { get; private set; }

    public Course? Course { get; private set; }

    public EnrollmentStatus Status { get; private set; } = EnrollmentStatus.Active;

    public decimal? Grade { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public static Enrollment Create(Guid studentId, Guid courseId) =>
        new(Guard.NotEmpty(studentId, "studentId"), Guard.NotEmpty(courseId, "courseId"));

    public void AssignGrade(decimal grade)
    {
        EnsureActive();
        Grade = Guard.InRange(grade, "grade", 0m, 10m);
    }

    public void Complete()
    {
        EnsureActive();
        Status = EnrollmentStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    public void Drop()
    {
        EnsureActive();
        Status = EnrollmentStatus.Dropped;
    }

    private void EnsureActive()
    {
        if (Status != EnrollmentStatus.Active)
        {
            throw DomainException.Conflict("enrollment_not_active", "A matrícula não está mais ativa.");
        }
    }
}
