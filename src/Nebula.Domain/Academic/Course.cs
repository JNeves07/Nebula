using Nebula.Domain.Common;

namespace Nebula.Domain.Academic;

/// <summary>Disciplina/oferta acadêmica com código único e carga em créditos.</summary>
public sealed class Course : Entity
{
    private Course()
    {
    }

    private Course(string code, string title, int credits, Guid? professorId)
    {
        Code = code;
        Title = title;
        Credits = credits;
        ProfessorId = professorId;
    }

    public string Code { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public int Credits { get; private set; }

    public Guid? ProfessorId { get; private set; }

    public bool IsActive { get; private set; } = true;

    public static Course Create(string code, string title, int credits, Guid? professorId = null)
    {
        var normalized = Guard.NotBlank(code, "code", 3, 10).ToUpperInvariant();
        if (!normalized.All(char.IsLetterOrDigit))
        {
            throw DomainException.Validation("code", "deve conter apenas letras e números.");
        }

        return new Course(
            normalized,
            Guard.NotBlank(title, "title", 3, 120),
            Guard.InRange(credits, "credits", 1, 12),
            professorId);
    }

    public void AssignProfessor(Guid professorId) => ProfessorId = Guard.NotEmpty(professorId, "professorId");

    public void Rename(string title) => Title = Guard.NotBlank(title, "title", 3, 120);

    public void Deactivate() => IsActive = false;
}
