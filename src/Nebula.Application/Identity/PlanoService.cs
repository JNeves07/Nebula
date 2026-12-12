using Nebula.Application.Abstractions;
using Nebula.Domain.Identity;

namespace Nebula.Application.Identity;

/// <summary>Casos de uso de planos (CRUD de catálogo de planos).</summary>
public sealed class PlanoService
{
    private readonly IApplicationDbContext _db;

    public PlanoService(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PlanoListResponse> ListarAsync(CancellationToken ct = default)
    {
        var planos = await _db.Planos
            .OrderBy(p => p.Codigo)
            .Select(p => new PlanoDto(
                p.Id,
                p.Codigo,
                p.Nome,
                p.PrecoMensalBRL,
                p.LimiteCursosGratuitos))
            .ToListAsync(ct);

        return new PlanoListResponse(planos);
    }

    public async Task<PlanoDto> ObterPorIdAsync(Guid id, CancellationToken ct = default)
    {
        var plano = await _db.Planos.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Plano {id} não encontrado.");

        return new PlanoDto(
            plano.Id,
            plano.Codigo,
            plano.Nome,
            plano.PrecoMensalBRL,
            plano.LimiteCursosGratuitos);
    }

    public async Task<PlanoDto> CriarAsync(PlanoCreateRequest request, CancellationToken ct = default)
    {
        var existente = await _db.Planos
            .AnyAsync(p => p.Codigo == request.Codigo, ct);
        if (existente)
            throw new InvalidOperationException($"Plano '{request.Codigo}' já existe.");

        var plano = new Plano
        {
            Codigo = request.Codigo,
            Nome = request.Nome,
            PrecoMensalBRL = request.PrecoMensalBRL,
            LimiteCursosGratuitos = request.LimiteCursosGratuitos,
        };

        _db.Planos.Add(plano);
        await _db.SaveChangesAsync(ct);

        return new PlanoDto(
            plano.Id,
            plano.Codigo,
            plano.Nome,
            plano.PrecoMensalBRL,
            plano.LimiteCursosGratuitos);
    }

    public async Task<PlanoDto> AtualizarAsync(Guid id, PlanoCreateRequest request, CancellationToken ct = default)
    {
        var plano = await _db.Planos.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Plano {id} não encontrado.");

        plano.Codigo = request.Codigo;
        plano.Nome = request.Nome;
        plano.PrecoMensalBRL = request.PrecoMensalBRL;
        plano.LimiteCursosGratuitos = request.LimiteCursosGratuitos;

        await _db.SaveChangesAsync(ct);

        return new PlanoDto(
            plano.Id,
            plano.Codigo,
            plano.Nome,
            plano.PrecoMensalBRL,
            plano.LimiteCursosGratuitos);
    }

    public async Task RemoverAsync(Guid id, CancellationToken ct = default)
    {
        var plano = await _db.Planos.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Plano {id} não encontrado.");

        _db.Planos.Remove(plano);
        await _db.SaveChangesAsync(ct);
    }
}
