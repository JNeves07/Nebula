namespace Nebula.Domain.Common;

/// <summary>
/// Violação de regra de negócio. Carrega um código estável para a API e o status HTTP sugerido.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message, int statusCode = 400)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
    }

    public string Code { get; }

    public int StatusCode { get; }

    public static DomainException Validation(string field, string message) =>
        new("validation_error", $"{field}: {message}", 400);

    public static DomainException NotFound(string resource, object id) =>
        new("not_found", $"{resource} '{id}' não encontrado.", 404);

    public static DomainException Conflict(string code, string message) =>
        new(code, message, 409);

    public static DomainException Forbidden(string message) =>
        new("forbidden", message, 403);
}
