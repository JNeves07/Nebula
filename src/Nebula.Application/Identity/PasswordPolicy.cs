using Nebula.Domain.Common;

namespace Nebula.Application.Identity;

public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    public static void Ensure(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinimumLength)
        {
            throw DomainException.Validation("password", $"deve ter ao menos {MinimumLength} caracteres.");
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) ||
            !password.Any(c => !char.IsLetterOrDigit(c)))
        {
            throw DomainException.Validation(
                "password",
                "deve conter maiúscula, minúscula, número e caractere especial.");
        }
    }
}
