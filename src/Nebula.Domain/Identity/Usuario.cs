using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

/// <summary>Perfil do usuário no Nebula (estudante, professor, coordenador, admin).</summary>
public sealed class Usuario : Entity
{
    private Usuario()
    {
    }

    private Usuario(string email, string nome, string papel, string plano)
    {
        Email = email;
        Nome = nome;
        Papel = papel;
        Plano = plano;
    }

    public string Email { get; private set; } = string.Empty;
    public string Nome { get; private set; } = string.Empty;
    public string Papel { get; private set; } = string.Empty; // estudante, professor, coordenador, admin
    public string Plano { get; private set; } = string.Empty; // gratuito, estudante, instituicao
    public bool IsActive { get; private set; } = true;

    public static Usuario Criar(string email, string nome, string papel, string plano = "gratuito") =>
        new(
            Guard.NotBlank(email, "email", 5, 254),
            Guard.NotBlank(nome, "nome", 2, 120),
            Guard.NotBlank(papel, "papel", 2, 30),
            Guard.NotBlank(plano, "plano", 2, 30)
        );

    public void AlterarNome(string nome) => Nome = Guard.NotBlank(nome, "nome", 2, 120);
    public void AlterarPapel(string papel) => Papel = Guard.NotBlank(papel, "papel", 2, 30);
    public void AlterarPlano(string plano) => Plano = Guard.NotBlank(plano, "plano", 2, 30);
    public void Desativar() => IsActive = false;
    public void Reativar() => IsActive = true;
}
