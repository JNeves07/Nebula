using Microsoft.EntityFrameworkCore;
using Nebula.Application.Abstractions;
using Nebula.Domain.Academic;
using Nebula.Domain.Common;
using Nebula.Domain.Identity;

namespace Nebula.Application.Academic;

public sealed class AcademicService
{
    private readonly IApplicationDbContext _db;

    public AcademicService(IApplicationDbContext db) => _db = db;

    public async Task<CourseResponse> CreateCourseAsync(
        Guid actorId,
        string actorRole,
        CreateCourseRequest request,
        CancellationToken ct = default)
    {
        var code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        var duplicate = await _db.Courses.AnyAsync(c => c.Code == code, ct);
        if (duplicate)
        {
            throw DomainException.Conflict("course_code_in_use", "Já existe uma disciplina com este código.");
        }

        var professorId = request.ProfessorId;
        if (professorId is null && actorRole == nameof(AccountRole.Professor))
        {
            professorId = actorId;
        }

        if (professorId is not null)
        {
            var professor = await _db.Accounts.SingleOrDefaultAsync(a => a.Id == professorId, ct)
                ?? throw DomainException.NotFound("Conta", professorId);
            if (professor.Role is not (AccountRole.Professor or AccountRole.Coordinator or AccountRole.Admin))
            {
                throw DomainException.Validation("professorId", "a conta informada não é docente.");
            }
        }

        var course = Course.Create(code, request.Title, request.Credits, professorId);
        _db.Courses.Add(course);
        await _db.SaveChangesAsync(ct);
        return Map(course);
    }

    public async Task<IReadOnlyList<CourseResponse>> ListCoursesAsync(CancellationToken ct = default) =>
        await _db.Courses
            .OrderBy(c => c.Code)
            .Select(c => new CourseResponse(c.Id, c.Code, c.Title, c.Credits, c.ProfessorId, c.IsActive))
            .ToListAsync(ct);

    public async Task<EnrollmentResponse> EnrollAsync(Guid studentId, EnrollRequest request, CancellationToken ct = default)
    {
        var course = await _db.Courses.SingleOrDefaultAsync(c => c.Id == request.CourseId, ct)
            ?? throw DomainException.NotFound("Disciplina", request.CourseId);

        if (!course.IsActive)
        {
            throw DomainException.Conflict("course_inactive", "A disciplina não está aberta para matrícula.");
        }

        var already = await _db.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.CourseId == request.CourseId, ct);
        if (already)
        {
            throw DomainException.Conflict("already_enrolled", "Você já está matriculado nesta disciplina.");
        }

        var enrollment = Enrollment.Create(studentId, request.CourseId);
        _db.Enrollments.Add(enrollment);
        await _db.SaveChangesAsync(ct);

        return new EnrollmentResponse(
            enrollment.Id,
            enrollment.StudentId,
            enrollment.CourseId,
            course.Code,
            course.Title,
            course.Credits,
            enrollment.Status.ToString(),
            enrollment.Grade,
            enrollment.CompletedAt);
    }

    public async Task<IReadOnlyList<EnrollmentResponse>> MyEnrollmentsAsync(Guid studentId, CancellationToken ct = default) =>
        await _db.Enrollments
            .Where(e => e.StudentId == studentId)
            .Include(e => e.Course)
            .OrderBy(e => e.Course!.Code)
            .Select(e => new EnrollmentResponse(
                e.Id,
                e.StudentId,
                e.CourseId,
                e.Course!.Code,
                e.Course.Title,
                e.Course.Credits,
                e.Status.ToString(),
                e.Grade,
                e.CompletedAt))
            .ToListAsync(ct);

    public async Task<EnrollmentResponse> AssignGradeAsync(
        Guid actorId,
        string actorRole,
        Guid enrollmentId,
        AssignGradeRequest request,
        CancellationToken ct = default)
    {
        var enrollment = await _db.Enrollments
            .Include(e => e.Course)
            .SingleOrDefaultAsync(e => e.Id == enrollmentId, ct)
            ?? throw DomainException.NotFound("Matrícula", enrollmentId);

        EnsureCanManage(actorId, actorRole, enrollment.Course!);
        enrollment.AssignGrade(request.Grade);
        await _db.SaveChangesAsync(ct);
        return Map(enrollment);
    }

    public async Task<EnrollmentResponse> CompleteAsync(
        Guid actorId,
        string actorRole,
        Guid enrollmentId,
        CancellationToken ct = default)
    {
        var enrollment = await _db.Enrollments
            .Include(e => e.Course)
            .SingleOrDefaultAsync(e => e.Id == enrollmentId, ct)
            ?? throw DomainException.NotFound("Matrícula", enrollmentId);

        EnsureCanManage(actorId, actorRole, enrollment.Course!);
        enrollment.Complete();
        await _db.SaveChangesAsync(ct);
        return Map(enrollment);
    }

    public async Task<AcademicSummary> SummaryAsync(Guid studentId, CancellationToken ct = default)
    {
        var enrollments = await _db.Enrollments
            .Include(e => e.Course)
            .Where(e => e.StudentId == studentId)
            .ToListAsync(ct);

        var active = enrollments.Count(e => e.Status == EnrollmentStatus.Active);
        var completed = enrollments.Count(e => e.Status == EnrollmentStatus.Completed);

        var graded = enrollments
            .Where(e => e.Grade is not null && e.Status == EnrollmentStatus.Completed)
            .ToList();

        decimal? average = null;
        if (graded.Count > 0)
        {
            var weight = graded.Sum(e => e.Course?.Credits ?? 1);
            average = Math.Round(graded.Sum(e => e.Grade!.Value * (e.Course?.Credits ?? 1)) / weight, 2);
        }

        return new AcademicSummary(active, completed, average);
    }

    private static void EnsureCanManage(Guid actorId, string actorRole, Course course)
    {
        var isCoordinator = actorRole is nameof(AccountRole.Coordinator) or nameof(AccountRole.Admin);
        if (!isCoordinator && course.ProfessorId != actorId)
        {
            throw DomainException.Forbidden("Apenas o docente da disciplina ou a coordenação podem executar esta ação.");
        }
    }

    private static CourseResponse Map(Course course) =>
        new(course.Id, course.Code, course.Title, course.Credits, course.ProfessorId, course.IsActive);

    private static EnrollmentResponse Map(Enrollment enrollment) =>
        new(
            enrollment.Id,
            enrollment.StudentId,
            enrollment.CourseId,
            enrollment.Course?.Code ?? string.Empty,
            enrollment.Course?.Title ?? string.Empty,
            enrollment.Course?.Credits ?? 0,
            enrollment.Status.ToString(),
            enrollment.Grade,
            enrollment.CompletedAt);
}
