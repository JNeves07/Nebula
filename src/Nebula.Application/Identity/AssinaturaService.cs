using Nebula.Application.Abstractions;
using Nebula.Domain.Identity;

namespace Nebula.Application.Identity;

/// <summary>Casos de uso de assinaturas (criar, alterar, cancelar, listar).</summary>
public sealed class AssinaturaService
{
    private readonly IApplicationDbContext _db;

    public AssinaturaService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<AssinaturaListResponse> ListarAsync(CancellationToken ct = default)
    {
        var assinaturas = await _db.Assinaturas
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AssinaturaDto(
                a.Id,
                a.UsuarioId,
                a.PlanoCodigo,
                a.Status,
                a.StripeSubId,
                a.StartedAt,
                a.EndsAt))
            .ToListAsync(ct);

        return new AssinaturaListResponse(assinaturas);
    }

    public async Task<AssinaturaDto> ObterPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var assinatura = await _db.Assinaturas
            .FirstOrDefaultAsync(a => a.UsuarioId == usuarioId, ct)
            ?? throw new KeyNotFoundException($"Usuário {usuarioId} não possui assinatura.");

        return new AssinaturaDto(
            assinatura.Id,
            assinatura.UsuarioId,
            assinatura.PlanoCodigo,
            assinatura.Status,
            assinatura.StripeSubId,
            assinatura.StartedAt,
            assinatura.EndsAt);
    }

    public async Task<AssinaturaDto> CriarAsync(AssinaturaCreateRequest request, CancellationToken ct = default)
    {
        var existente = await _db.Assinaturas
            .AnyAsync(a => a.UsuarioId == request.UsuarioId, ct);
        if (existente)
            throw new InvalidOperationException($"Usuário {request.UsuarioId} já possui assinatura.");

        var assinatura = Assinatura.Criar(request.UsuarioId, request.PlanoCodigo, request.StripeSubId);

        _db.Assinaturas.Add(assinatura);
        await _db.SaveChangesAsync(ct);

        return new AssinaturaDto(
            assinatura.Id,
            assinatura.UsuarioId,
            assinatura.PlanoCodigo,
            assinatura.Status,
            assinatura.StripeSubId,
            assinatura.StartedAt,
            assinatura.EndsAt);
    }

    public async Task<AssinaturaDto> AtualizarAsync(Guid id, AssinaturaUpdateRequest request, CancellationToken ct = default)
    {
        var assinatura = await _db.Assinaturas.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Assinatura {id} não encontrada.");

        assinatura.AlterarPlano(request.PlanoCodigo, request.StripeSubId);
        await _db.SaveChangesAsync(ct);

        return new AssinaturaDto(
            assinatura.Id,
            assinatura.UsuarioId,
            assinatura.PlanoCodigo,
            assinatura.Status,
            assinatura.StripeSubId,
            assinatura.StartedAt,
            assinatura.EndsAt);
    }

    public async Task CancelarAsync(Guid id, CancellationToken ct = default)
    {
        var assinatura = await _db.Assinaturas.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Assinatura {id} não encontrada.");

        assinatura.Cancelar();
        await _db.SaveChangesAsync(ct);
    }

    public async Task ExpirarAsync(Guid id, CancellationToken ct = default)
    {
        var assinatura = await _db.Assinaturas.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Assinatura {id} não encontrada.");

        assinatura.Expirar();
        await _db.SaveChangesAsync(ct);
    }
}
