using Nebula.Domain.Academic;
using Nebula.Domain.Common;

namespace Nebula.Tests.Domain;

public sealed class AcademicTests
{
    [Fact]
    public void Course_normaliza_codigo()
    {
        var course = Course.Create(" neb101 ", "Estruturas de Dados", 6);
        Assert.Equal("NEB101", course.Code);
    }

    [Theory]
    [InlineData("NE B101")]
    [InlineData("NE")]
    public void Course_rejeita_codigo_invalido(string code)
    {
        Assert.Throws<DomainException>(() => Course.Create(code, "Disciplina", 4));
    }

    [Fact]
    public void Enrollment_aceita_nota_no_intervalo_e_conclui()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid());
        enrollment.AssignGrade(9.5m);
        enrollment.Complete();

        Assert.Equal(9.5m, enrollment.Grade);
        Assert.Equal(EnrollmentStatus.Completed, enrollment.Status);
        Assert.NotNull(enrollment.CompletedAt);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(10.1)]
    public void Enrollment_rejeita_nota_fora_do_intervalo(decimal grade)
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<DomainException>(() => enrollment.AssignGrade(grade));
    }

    [Fact]
    public void Enrollment_nao_altera_depois_de_concluida()
    {
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid());
        enrollment.Complete();

        Assert.Throws<DomainException>(() => enrollment.AssignGrade(8m));
    }
}
