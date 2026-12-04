using Nebula.Domain.Common;
using Nebula.Domain.Groups;

namespace Nebula.Tests.Domain;

public sealed class GroupsTests
{
    [Fact]
    public void Grupo_presencial_exige_local()
    {
        Assert.Throws<DomainException>(() =>
            StudyGroup.Create(Guid.NewGuid(), "Grupo", "Matéria", "Descrição longa do grupo", 5, StudyGroupMode.InPerson, null, null));
    }

    [Fact]
    public void Dono_entra_automaticamente_e_nao_pode_sair()
    {
        var owner = Guid.NewGuid();
        var group = StudyGroup.Create(owner, "Grupo", "Matéria", "Descrição longa do grupo", 5, StudyGroupMode.Online, null, null);

        Assert.Equal(1, group.MemberCount);
        Assert.Throws<DomainException>(() => group.Leave(owner));
    }

    [Fact]
    public void Grupo_respeita_capacidade()
    {
        var group = StudyGroup.Create(Guid.NewGuid(), "Grupo", "Matéria", "Descrição longa do grupo", 2, StudyGroupMode.Online, null, null);
        group.Join(Guid.NewGuid());

        Assert.True(group.IsFull);
        Assert.Throws<DomainException>(() => group.Join(Guid.NewGuid()));
    }

    [Fact]
    public void Membro_pode_sair()
    {
        var group = StudyGroup.Create(Guid.NewGuid(), "Grupo", "Matéria", "Descrição longa do grupo", 3, StudyGroupMode.Online, null, null);
        var member = Guid.NewGuid();
        group.Join(member);

        group.Leave(member);

        Assert.Equal(1, group.MemberCount);
    }
}
