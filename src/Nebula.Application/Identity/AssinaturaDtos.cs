namespace Nebula.Application.Identity;

/// <summary>DTO de assinatura ativa de um usuário.</summary>
public sealed record AssinaturaDto(
    Guid Id,
    Guid UsuarioId,
    string PlanoCodigo,
    string Status,
    string? StripeSubId,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndsAt);

/// <summary>Requisição para criar ou atualizar uma assinatura.</summary>
public sealed record AssinaturaCreateRequest(
    Guid UsuarioId,
    string PlanoCodigo,
    string? StripeSubId = null);

/// <summary>Requisição para alterar o plano de uma assinatura existente.</summary>
public sealed record AssinaturaUpdateRequest(
    string PlanoCodigo,
    string? StripeSubId = null);

/// <summary>Resposta de listagem de assinaturas.</summary>
public sealed record AssinaturaListResponse(IReadOnlyList<AssinaturaDto> Assinaturas);
