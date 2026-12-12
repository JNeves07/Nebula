using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Identity;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/assinaturas")]
[Authorize]
public sealed class AssinaturasController : ControllerBase
{
    private readonly AssinaturaService _assinaturas;

    public AssinaturasController(AssinaturaService assinaturas)
    {
        _assinaturas = assinaturas;
    }

    [HttpGet]
    public async Task<ActionResult<AssinaturaListResponse>> Listar(CancellationToken ct) =>
        Ok(await _assinaturas.ListarAsync(ct));

    [HttpGet("usuario/{usuarioId:guid}")]
    public async Task<ActionResult<AssinaturaDto>> ObterPorUsuario(Guid usuarioId, CancellationToken ct)
    {
        try
        {
            return Ok(await _assinaturas.ObterPorUsuarioAsync(usuarioId, ct));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<ActionResult<AssinaturaDto>> Criar(AssinaturaCreateRequest request, CancellationToken ct)
    {
        try
        {
            var assinatura = await _assinaturas.CriarAsync(request, ct);
            return CreatedAtAction(nameof(ObterPorUsuario), new { usuarioId = assinatura.UsuarioId }, assinatura);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AssinaturaDto>> Atualizar(Guid id, AssinaturaUpdateRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _assinaturas.AtualizarAsync(id, request, ct));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id:guid}/cancelar")]
    public async Task<IActionResult> Cancelar(Guid id, CancellationToken ct)
    {
        try
        {
            await _assinaturas.CancelarAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id:guid}/expirar")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Expirar(Guid id, CancellationToken ct)
    {
        try
        {
            await _assinaturas.ExpirarAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
