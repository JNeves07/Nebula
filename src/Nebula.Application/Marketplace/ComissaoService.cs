using Nebula.Application.Abstractions;
using Nebula.Domain.Identity;
using Nebula.Domain.Marketplace;

namespace Nebula.Application.Marketplace;

public sealed class ComissaoService
{
    private readonly IApplicationDbContext _db;

    public ComissaoService(IApplicationDbContext db) => _db = db;

    public async Task<Comissao> GerarComissaoAsync(Guid vendedorId, Guid listingId, decimal valorVendaCents, CancellationToken ct = default)
    {
        var percentual = await _db.ComissaoConfigs
            .Where(c => c.Categoria == "livro")
            .Select(c => c.Percentual)
            .FirstOrDefaultAsync(ct) ?? 10m;

        var comissao = Comissao.Criar(vendedorId, listingId, valorVendaCents, percentual);
        _db.Comissoes.Add(comissao);
        await _db.SaveChangesAsync(ct);
        return comissao;
    }

    public async Task PagarComissaoAsync(Guid id, CancellationToken ct = default)
    {
        var comissao = await _db.Comissoes.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"Comissão {id} não encontrada.");
        comissao.Pagar();
        await _db.SaveChangesAsync(ct);
    }
}
