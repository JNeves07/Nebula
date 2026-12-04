using System.Text.RegularExpressions;

namespace Nebula.Domain.Common;

/// <summary>Nome de pessoa com espaços normalizados.</summary>
public sealed record PersonName
{
    private static readonly Regex ExtraSpaces = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private PersonName(string value) => Value = value;

    public string Value { get; }

    public static PersonName Create(string? value)
    {
        var collapsed = ExtraSpaces.Replace((value ?? string.Empty).Trim(), " ");
        if (collapsed.Length < 3 || collapsed.Length > 120)
        {
            throw DomainException.Validation("nome", "deve ter entre 3 e 120 caracteres.");
        }

        return new PersonName(collapsed);
    }

    public override string ToString() => Value;
}
