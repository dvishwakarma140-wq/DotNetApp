using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MyApp.Application.Auth;

namespace MyApp.Infrastructure.Auth;

public sealed class JwtAccessTokenGenerator(
    IOptions<JwtSettings> jwtSettings,
    TimeProvider timeProvider) : IAccessTokenGenerator
{
    public AccessToken CreateAccessToken(AuthenticatedUser user)
    {
        var settings = jwtSettings.Value;
        var now = timeProvider.GetUtcNow();
        var expiresIn = checked(settings.AccessTokenMinutes * 60);
        var expiresAt = now.AddSeconds(expiresIn);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            now.UtcDateTime,
            expiresAt.UtcDateTime,
            credentials);

        return new AccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresIn);
    }
}
