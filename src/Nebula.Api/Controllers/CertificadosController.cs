using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Identity;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/certificados")]
[Authorize]
public sealed class CertificadosController : ControllerBase
{
    private readonly CertificadoService _certificados;

    public CertificadosController(CertificadoService certificados) => _certificados = certificados;

    [HttpPost("emitir")]
    public async Task<IActionResult> Emitir([FromQuery] Guid usuarioId, [FromQuery] Guid cursoId, CancellationToken ct)
    {
        var cert = await _certificados.EmitirAsync(usuarioId, cursoId, ct);
        return Ok(new { cert.Id, cert.CodigoHash, cert.EmitidoEm });
    }

    [HttpGet("validar/{codigoHash}")]
    [AllowAnonymous]
    public async Task<IActionResult> Validar(string codigoHash, CancellationToken ct)
    {
        var cert = await _certificados.ValidarAsync(codigoHash, ct);
        if (cert is null) return NotFound();
        return Ok(new { cert.Id, cert.UsuarioId, cert.CursoId, cert.ValidadoEm });
    }
}
