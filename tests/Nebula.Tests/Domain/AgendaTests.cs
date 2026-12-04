using Nebula.Domain.Agenda;
using Nebula.Domain.Common;

namespace Nebula.Tests.Domain;

public sealed class AgendaTests
{
    [Fact]
    public void Tarefa_conclui_e_reabre()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Estudar", TaskPriority.High, "Estudos", null, null);

        task.Complete();
        Assert.True(task.IsCompleted);
        Assert.NotNull(task.CompletedAt);

        task.Reopen();
        Assert.False(task.IsCompleted);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void Nao_conclui_duas_vezes()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Estudar", TaskPriority.Low, "Estudos", null, null);
        task.Complete();

        Assert.Throws<DomainException>(() => task.Complete());
    }

    [Fact]
    public void Detecta_atraso()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Estudar", TaskPriority.Medium, "Estudos", DateTimeOffset.UtcNow.AddDays(-1), null);
        Assert.True(task.IsOverdue);

        task.Complete();
        Assert.False(task.IsOverdue);
    }

    [Fact]
    public void Rejeita_titulo_curto()
    {
        Assert.Throws<DomainException>(() =>
            TaskItem.Create(Guid.NewGuid(), "ab", TaskPriority.Low, "Estudos", null, null));
    }
}
