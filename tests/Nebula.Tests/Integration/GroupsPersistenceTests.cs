using Microsoft.EntityFrameworkCore;
using Nebula.Application.Groups;
using Nebula.Domain.Common;
using Nebula.Domain.Groups;
using Nebula.Infrastructure.Persistence;
using Nebula.Infrastructure.Security;

namespace Nebula.Tests.Integration;

public sealed class GroupsPersistenceTests
{
    private static DbContextOptions<NebulaDbContext> Options(string path) =>
        new DbContextOptionsBuilder<NebulaDbContext>()
            .UseSqlite($"Data Source={path}")
            .Options;

    [Fact]
    public async Task Servico_persiste_participacao_em_grupo_criado_em_outra_requisicao()
    {
        var path = Path.Combine(Path.GetTempPath(), $"nebula-groups-{Guid.NewGuid():N}.db");

        try
        {
            await using (var db = new NebulaDbContext(Options(path)))
            {
                await db.Database.EnsureCreatedAsync();
                await DbSeeder.SeedAsync(db, new Pbkdf2PasswordHasher(), "Nebula@123");
            }

            Guid groupId;
            Guid student2Id;

            await using (var db = new NebulaDbContext(Options(path)))
            {
                var student = await db.Accounts.SingleAsync(a => a.Email == Email.Create("aluno@nebula.dev"));
                student2Id = (await db.Accounts.SingleAsync(a => a.Email == Email.Create("aluna@nebula.dev"))).Id;

                var service = new StudyGroupService(db);
                var created = await service.CreateAsync(student.Id, new CreateGroupRequest(
                    "Grupo de teste",
                    "Testes",
                    "Grupo criado para reproduzir o fluxo da API.",
                    5,
                    "Online",
                    null,
                    null));

                groupId = created.Id;
                Assert.Equal(1, created.MemberCount);
            }

            await using (var db = new NebulaDbContext(Options(path)))
            {
                var service = new StudyGroupService(db);
                var joined = await service.JoinAsync(student2Id, groupId);

                Assert.Equal(2, joined.MemberCount);

                var persisted = await db.GroupMemberships
                    .AsNoTracking()
                    .CountAsync(m => m.StudyGroupId == groupId);
                Assert.Equal(2, persisted);
            }
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
            }
        }
    }
}
