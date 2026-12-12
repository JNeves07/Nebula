using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Marketplace;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/comissoes")]
[Authorize]
public sealed class ComissoesController : ControllerBase
{
    private readonly ComissaoService _comissoes;

    public ComissoesController(ComissaoService comissoes) => _comissoes = comissoes;

    [HttpPost("gerar")]
    public async Task<IActionResult> Gerar([FromQuery] Guid vendedorId, [FromQuery] Guid listingId, [FromQuery] decimal valorVendaCents, CancellationToken ct)
    {
        var comissao = await _comissoes.GerarComissaoAsync(vendedorId, listingId, valorVendaCents, ct);
        return Ok(new { comissao.Id, comissao.ValorComissaoCents, comissao.Status });
    }

    [HttpPost("{id:guid}/pagar")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Pagar(Guid id, CancellationToken ct)
    {
        await _comissoes.PagarComissaoAsync(id, ct);
        return NoContent();
    }
}
