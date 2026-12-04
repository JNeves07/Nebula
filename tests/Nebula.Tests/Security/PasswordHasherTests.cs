using Nebula.Infrastructure.Security;

namespace Nebula.Tests.Security;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_e_verificado()
    {
        var hash = _hasher.Hash("Nebula@123");

        Assert.True(_hasher.Verify("Nebula@123", hash));
        Assert.False(_hasher.Verify("Nebula@124", hash));
    }

    [Fact]
    public void Hash_usa_salt_aleatorio()
    {
        var first = _hasher.Hash("Nebula@123");
        var second = _hasher.Hash("Nebula@123");

        Assert.NotEqual(first, second);
        Assert.StartsWith("pbkdf2-sha256$", first);
    }

    [Fact]
    public void Hash_invalido_nao_quebra()
    {
        Assert.False(_hasher.Verify("Nebula@123", "formato-invalido"));
    }
}
