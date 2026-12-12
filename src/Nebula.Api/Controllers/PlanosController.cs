using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Identity;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/planos")]
[Authorize]
public sealed class PlanosController : ControllerBase
{
    private readonly PlanoService _planos;

    public PlanosController(PlanoService planos)
    {
        _planos = planos;
    }

    [HttpGet]
    public async Task<ActionResult<PlanoListResponse>> Listar(CancellationToken ct) =>
        Ok(await _planos.ListarAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PlanoDto>> Obter(Guid id, CancellationToken ct)
    {
        try
        {
            return Ok(await _planos.ObterPorIdAsync(id, ct));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    [Authorize(Policy = "Admin")]
    public async Task<ActionResult<PlanoDto>> Criar(PlanoCreateRequest request, CancellationToken ct)
    {
        try
        {
            var plano = await _planos.CriarAsync(request, ct);
            return CreatedAtAction(nameof(Obter), new { id = plano.Id }, plano);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    public async Task<ActionResult<PlanoDto>> Atualizar(Guid id, PlanoCreateRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await _planos.AtualizarAsync(id, request, ct));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Remover(Guid id, CancellationToken ct)
    {
        try
        {
            await _planos.RemoverAsync(id, ct);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
