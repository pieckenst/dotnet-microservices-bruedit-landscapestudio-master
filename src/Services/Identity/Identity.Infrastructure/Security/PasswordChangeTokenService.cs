using Identity.Application.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Identity.Infrastructure.Security;

public sealed class PasswordChangeTokenService(IConfiguration configuration) : IPasswordChangeTokenService
{
    private const string Purpose = "initial-password-change";

    public GeneratedPasswordChangeToken Generate(Guid userId, DateTime nowUtc)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A user id is required.", nameof(userId));
        var issuedAt = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        var expiresAt = issuedAt.AddMinutes(15);
        var credentials = new SigningCredentials(GetSigningKey(), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            GetIssuer(), GetAudience(),
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim("purpose", Purpose),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ],
            issuedAt, expiresAt, credentials);
        return new GeneratedPasswordChangeToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public Guid Validate(string token, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new UnauthorizedAccessException("The password-change token is invalid or expired.");
        try
        {
            var principal = new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = GetSigningKey(),
                ValidateIssuer = true,
                ValidIssuer = GetIssuer(),
                ValidateAudience = true,
                ValidAudience = GetAudience(),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                LifetimeValidator = (notBefore, expires, _, _) =>
                {
                    var now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
                    return (notBefore is null || notBefore <= now) && expires is not null && expires > now;
                }
            }, out _);
            var purpose = principal.FindFirst("purpose")?.Value;
            var subject = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                          ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.Equals(purpose, Purpose, StringComparison.Ordinal) || !Guid.TryParse(subject, out var userId))
                throw new UnauthorizedAccessException("The password-change token is invalid or expired.");
            return userId;
        }
        catch (SecurityTokenException exception)
        {
            throw new UnauthorizedAccessException("The password-change token is invalid or expired.", exception);
        }
    }

    private SymmetricSecurityKey GetSigningKey()
    {
        var keyText = configuration["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(keyText) || Encoding.UTF8.GetByteCount(keyText) < 32)
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 UTF-8 bytes.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText));
    }

    private string GetIssuer() => (configuration["Jwt:Issuer"] ?? "LandscapeStudio.Identity") + ".PasswordChange";
    private string GetAudience() => (configuration["Jwt:Audience"] ?? "LandscapeStudio.Clients") + ".PasswordChange";
}
