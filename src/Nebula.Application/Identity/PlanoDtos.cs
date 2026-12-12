namespace Nebula.Application.Identity;

/// <summary>DTO para criação/consulta de planos.</summary>
public sealed record PlanoDto(
    Guid Id,
    string Codigo,
    string Nome,
    decimal PrecoMensalBRL,
    int LimiteCursosGratuitos);

/// <summary>Requisição para criar ou atualizar um plano.</summary>
public sealed record PlanoCreateRequest(
    string Codigo,
    string Nome,
    decimal PrecoMensalBRL,
    int LimiteCursosGratuitos);

/// <summary>Resposta de listagem de planos.</summary>
public sealed record PlanoListResponse(IReadOnlyList<PlanoDto> Planos);
