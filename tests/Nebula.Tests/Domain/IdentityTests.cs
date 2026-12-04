using Nebula.Application.Identity;
using Nebula.Domain.Common;
using Nebula.Domain.Identity;

namespace Nebula.Tests.Domain;

public sealed class IdentityTests
{
    [Fact]
    public void Account_normaliza_email_e_nome()
    {
        var account = Account.Create("  JOAO@Example.COM ", "  João   Marcelo ", new string('x', 24));

        Assert.Equal("joao@example.com", account.Email.Value);
        Assert.Equal("João Marcelo", account.Name.Value);
        Assert.Equal(AccountRole.Student, account.Role);
        Assert.True(account.IsActive);
    }

    [Fact]
    public void Account_nao_aceita_email_invalido()
    {
        Assert.Throws<DomainException>(() =>
            Account.Create("sem-arroba", "João Marcelo", new string('x', 24)));
    }

    [Theory]
    [InlineData("curta1!")]
    [InlineData("semnumero!")]
    [InlineData("semmaiuscula1!")]
    [InlineData("SEMMINUSCULA1!")]
    public void PasswordPolicy_rejeita_senhas_fracas(string password)
    {
        Assert.Throws<DomainException>(() => PasswordPolicy.Ensure(password));
    }

    [Fact]
    public void PasswordPolicy_aceita_senha_forte()
    {
        PasswordPolicy.Ensure("Nebula@123");
    }

    [Fact]
    public void RefreshToken_expira_e_revoga()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), new string('a', 64), DateTimeOffset.UtcNow.AddDays(1));
        Assert.True(token.IsActive);

        token.Revoke();
        Assert.False(token.IsActive);
        Assert.NotNull(token.RevokedAt);
    }

    [Fact]
    public void Deactivate_revoga_todos_os_tokens()
    {
        var account = Account.Create("a@b.com", "Conta Teste", new string('x', 24));
        account.RefreshTokens.Add(RefreshToken.Issue(account.Id, new string('b', 64), DateTimeOffset.UtcNow.AddDays(1)));

        account.Deactivate();

        Assert.False(account.IsActive);
        Assert.All(account.RefreshTokens, token => Assert.False(token.IsActive));
    }
}
