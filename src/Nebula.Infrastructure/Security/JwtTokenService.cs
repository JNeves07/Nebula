using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nebula.Application.Abstractions;
using Nebula.Domain.Identity;

namespace Nebula.Infrastructure.Security;

public sealed class JwtTokenService : ITokenService
{
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtOptions _options;
    private readonly IClock _clock;

    public JwtTokenService(IOptions<JwtOptions> options, IClock clock)
    {
        _options = options.Value;
        _clock = clock;

        if (string.IsNullOrWhiteSpace(_options.Key) || Encoding.UTF8.GetByteCount(_options.Key) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key deve ter pelo menos 32 bytes. Configure via appsettings ou variável de ambiente.");
        }
    }

    public TokenPair CreateTokens(Account account, string? createdBy = null)
    {
        var now = _clock.UtcNow;
        var accessExpires = now.AddMinutes(_options.AccessMinutes);
        var refreshExpires = now.AddDays(_options.RefreshDays);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new Claim(ClaimTypes.Email, account.Email.Value),
            new Claim(JwtRegisteredClaimNames.Email, account.Email.Value),
            new Claim(ClaimTypes.Name, account.Name.Value),
            new Claim(ClaimTypes.Role, account.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
            SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = now.UtcDateTime,
            Expires = accessExpires.UtcDateTime,
            SigningCredentials = credentials
        };

        var accessToken = Handler.CreateToken(descriptor);
        var refreshToken = $"{Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48))}.{Guid.NewGuid():N}";

        return new TokenPair(accessToken, accessExpires, refreshToken, refreshExpires);
    }

    public string HashRefreshToken(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
