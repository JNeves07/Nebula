using System.Text.RegularExpressions;

namespace Nebula.Domain.Common;

/// <summary>E-mail normalizado (minúsculo, sem espaços) e validado.</summary>
public sealed record Email
{
    private static readonly Regex Pattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Email Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw DomainException.Validation("email", "é obrigatório.");
        }

        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length > 254 || !Pattern.IsMatch(normalized))
        {
            throw DomainException.Validation("email", "formato inválido.");
        }

        return new Email(normalized);
    }

    public override string ToString() => Value;
}
