using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nebula.Application.Abstractions;
using Nebula.Application.Identity;
using Stripe;

namespace Nebula.Api.Controllers;

[ApiController]
[Route("api/paywall")]
[Authorize]
public sealed class PaywallController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IConfiguration _config;

    public PaywallController(IApplicationDbContext db, ICurrentUser current, IConfiguration config)
    {
        _db = db;
        _current = current;
        _config = config;
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<CheckoutResponse>> Checkout(
        CheckoutRequest request,
        CancellationToken ct)
    {
        var secretKey = _config["Stripe:SecretKey"];
        if (string.IsNullOrWhiteSpace(secretKey))
            return Problem(statusCode: 501, detail: "Stripe não configurado.");

        StripeConfiguration.ApiKey = secretKey;

        var usuarioId = _current.RequireId();
        var usuario = await _db.Accounts.FindAsync(new object?[] { usuarioId }, ct);
        if (usuario is null)
            return NotFound();

        var precos = new Dictionary<string, long>
        {
            ["estudante"] = 4900,      // R$ 49,00 em centavos
            ["instituicao"] = 29900,   // R$ 299,00 em centavos
        };

        if (!precos.TryGetValue(request.Plano, out var unitAmount))
            return BadRequest("Plano inválido.");

        var options = new SessionCreateOptions
        {
            Mode = "subscription",
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<SessionLineItemOptions>
            {
                new()
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "brl",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"Nebula - {request.Plano}",
                        },
                        UnitAmount = unitAmount,
                        Recurring = new SessionLineItemPriceDataRecurringOptions
                        {
                            Interval = "month",
                        },
                    },
                    Quantity = 1,
                },
            },
            Metadata = new Dictionary<string, string>
            {
                ["usuario_id"] = usuarioId.ToString(),
                ["plano"] = request.Plano,
            },
            SuccessUrl = "https://app.nebula.com.br/pagina/sucesso",
            CancelUrl = "https://app.nebula.com.br/pagina/cancelado",
        };

        var service = new SessionService();
        var sessao = await service.CreateAsync(options, cancellationToken: ct);

        return Ok(new CheckoutResponse(sessao.Url));
    }

    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        var webhookSecret = _config["Stripe:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(webhookSecret))
            return Problem(statusCode: 501, detail: "Webhook não configurado.");

        var json = await new StreamReader(Request.Body).ReadToEndAsync(ct);
        var stripeEvent = EventUtility.ConstructEvent(json, Request.Headers["Stripe-Signature"], webhookSecret);

        if (stripeEvent.Type == Events.CheckoutSessionCompleted)
        {
            var sessao = stripeEvent.Data.Object as Session;
            if (sessao is null)
                return BadRequest();

            var usuarioId = Guid.Parse(sessao.Metadata["usuario_id"]);
            var plano = sessao.Metadata["plano"];
            var stripeSubId = sessao.SubscriptionId;

            var assinatura = await _db.Assinaturas
                .FirstOrDefaultAsync(a => a.UsuarioId == usuarioId, ct);

            if (assinatura is null)
            {
                _db.Assinaturas.Add(new Assinatura
                {
                    UsuarioId = usuarioId,
                    PlanoCodigo = plano,
                    Status = "ativo",
                    StripeSubId = stripeSubId,
                    StartedAt = DateTimeOffset.UtcNow,
                });
            }
            else
            {
                assinatura.AlterarPlano(plano, stripeSubId);
            }

            var usuario = await _db.Accounts.FindAsync(new object?[] { usuarioId }, ct);
            if (usuario is not null)
                usuario.ChangeRole(plano == "instituicao" ? AccountRole.Admin : AccountRole.Student);

            await _db.SaveChangesAsync(ct);
        }

        return Ok();
    }
}
