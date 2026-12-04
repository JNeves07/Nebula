using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Academic;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/academic")]
[Authorize]
public sealed class AcademicController : ControllerBase
{
    private readonly AcademicService _academic;
    private readonly ICurrentUser _current;

    public AcademicController(AcademicService academic, ICurrentUser current)
    {
        _academic = academic;
        _current = current;
    }

    [HttpGet("courses")]
    public async Task<ActionResult<IReadOnlyList<CourseResponse>>> Courses(CancellationToken ct) =>
        Ok(await _academic.ListCoursesAsync(ct));

    [HttpPost("courses")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<CourseResponse>> CreateCourse(
        CreateCourseRequest request,
        CancellationToken ct) =>
        Ok(await _academic.CreateCourseAsync(_current.RequireId(), _current.Role ?? string.Empty, request, ct));

    [HttpPost("enrollments")]
    public async Task<ActionResult<EnrollmentResponse>> Enroll(EnrollRequest request, CancellationToken ct) =>
        Ok(await _academic.EnrollAsync(_current.RequireId(), request, ct));

    [HttpGet("enrollments/me")]
    public async Task<ActionResult<IReadOnlyList<EnrollmentResponse>>> MyEnrollments(CancellationToken ct) =>
        Ok(await _academic.MyEnrollmentsAsync(_current.RequireId(), ct));

    [HttpPost("enrollments/{id:guid}/grade")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<EnrollmentResponse>> AssignGrade(
        Guid id,
        AssignGradeRequest request,
        CancellationToken ct) =>
        Ok(await _academic.AssignGradeAsync(_current.RequireId(), _current.Role ?? string.Empty, id, request, ct));

    [HttpPost("enrollments/{id:guid}/complete")]
    [Authorize(Policy = "ProfessorOrCoordinator")]
    public async Task<ActionResult<EnrollmentResponse>> Complete(Guid id, CancellationToken ct) =>
        Ok(await _academic.CompleteAsync(_current.RequireId(), _current.Role ?? string.Empty, id, ct));

    [HttpGet("summary")]
    public async Task<ActionResult<AcademicSummary>> Summary(CancellationToken ct) =>
        Ok(await _academic.SummaryAsync(_current.RequireId(), ct));
}
