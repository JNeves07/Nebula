using Microsoft.AspNetCore.Mvc;

namespace Nebula.Api.Middleware;

/// <summary>
/// Exige HTTPS quando a API roda atrás de um proxy que termina TLS. Confia em
/// <c>X-Forwarded-Proto</c> apenas para os proxies configurados no pipeline.
/// </summary>
public sealed class HttpsRequiredMiddleware
{
    private readonly RequestDelegate _next;

    public HttpsRequiredMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.IsHttps)
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "https_required",
            Detail = "Esta API só aceita requisições por HTTPS.",
            Type = "https://nebula.dev/errors/https_required",
            Instance = context.Request.Path
        });
    }
}
