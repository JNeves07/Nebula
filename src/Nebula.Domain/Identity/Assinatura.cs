using Nebula.Domain.Common;

namespace Nebula.Domain.Identity;

/// <summary>Assinatura ativa de um usuário no Nebula.</summary>
public sealed class Assinatura : Entity
{
    private Assinatura()
    {
    }

    private Assinatura(Guid usuarioId, string planoCodigo, string status, string? stripeSubId)
    {
        UsuarioId = usuarioId;
        PlanoCodigo = planoCodigo;
        Status = status;
        StripeSubId = stripeSubId;
    }

    public Guid UsuarioId { get; private set; }
    public string PlanoCodigo { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty; // ativo, cancelado, expirado
    public string? StripeSubId { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? EndsAt { get; private set; }

    public static Assinatura Criar(Guid usuarioId, string planoCodigo, string? stripeSubId = null) =>
        new(usuarioId, planoCodigo, "ativo", stripeSubId)
        {
            StartedAt = DateTimeOffset.UtcNow
        };

    public void AlterarPlano(string novoPlanoCodigo, string? novoStripeSubId = null)
    {
        PlanoCodigo = novoPlanoCodigo;
        StripeSubId = novoStripeSubId;
        Status = "ativo";
        StartedAt = DateTimeOffset.UtcNow;
        EndsAt = null;
    }

    public void Cancelar() => Status = "cancelado";

    public void Expirar() => Status = "expirado";
}
