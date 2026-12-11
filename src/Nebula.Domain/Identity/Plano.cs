using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

/// <summary>Plano de assinatura do Nebula (gratuito, estudante, instituicao).</summary>
public sealed class Plano : Entity
{
    private Plano()
    {
    }

    private Plano(string codigo, string nome, decimal precoMensalBRL, int limiteCursosGratuitos)
    {
        Codigo = codigo;
        Nome = nome;
        PrecoMensalBRL = precoMensalBRL;
        LimiteCursosGratuitos = limiteCursosGratuitos;
    }

    public string Codigo { get; private set; } = string.Empty; // gratuito, estudante, instituicao
    public string Nome { get; private set; } = string.Empty;
    public decimal PrecoMensalBRL { get; private set; }
    public int LimiteCursosGratuitos { get; private set; }

    public static Plano Gratuito() =>
        new("gratuito", "Gratuito", 0, 1);

    public static Plano Estudante() =>
        new("estudante", "Estudante", 4900m / 100m, 10); // R$ 49,00

    public static Plano Instituicao() =>
        new("instituicao", "Instituição", 29900m / 100m, 500); // R$ 299,00
}
