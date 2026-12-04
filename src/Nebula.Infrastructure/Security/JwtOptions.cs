namespace Nebula.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Nebula";

    public string Audience { get; set; } = "Nebula";

    public string Key { get; set; } = string.Empty;

    public int AccessMinutes { get; set; } = 30;

    public int RefreshDays { get; set; } = 7;
}
