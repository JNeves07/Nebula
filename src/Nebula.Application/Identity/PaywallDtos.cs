namespace Nebula.Application.Identity;

public sealed record CheckoutRequest(string Plano);

public sealed record CheckoutResponse(string Url);
