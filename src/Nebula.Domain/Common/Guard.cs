namespace Nebula.Domain.Common;

/// <summary>Cláusulas de guarda reutilizáveis para manter as invariantes no domínio.</summary>
public static class Guard
{
    public static string NotBlank(string? value, string field, int min = 1, int max = 500)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw DomainException.Validation(field, "é obrigatório.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length < min || trimmed.Length > max)
        {
            throw DomainException.Validation(field, $"deve ter entre {min} e {max} caracteres.");
        }

        return trimmed;
    }

    public static Guid NotEmpty(Guid value, string field)
    {
        if (value == Guid.Empty)
        {
            throw DomainException.Validation(field, "é obrigatório.");
        }

        return value;
    }

    public static int InRange(int value, string field, int min, int max)
    {
        if (value < min || value > max)
        {
            throw DomainException.Validation(field, $"deve estar entre {min} e {max}.");
        }

        return value;
    }

    public static decimal InRange(decimal value, string field, decimal min, decimal max)
    {
        if (value < min || value > max)
        {
            throw DomainException.Validation(field, $"deve estar entre {min} e {max}.");
        }

        return value;
    }

    public static T NotNull<T>(T? value, string field)
        where T : class
    {
        if (value is null)
        {
            throw DomainException.Validation(field, "é obrigatório.");
        }

        return value;
    }
}
