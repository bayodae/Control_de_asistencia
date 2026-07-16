using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Sicad.Api.Configuration;
using Sicad.Api.Contracts;
using Sicad.Api.Domain;

namespace Sicad.Api.Services;

public interface IJwtTokenService
{
    LoginResponse Create(ApplicationUser user, string role, string? docente);
}

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : IJwtTokenService
{
    public LoginResponse Create(ApplicationUser user, string role, string? docente)
    {
        var jwt = options.Value;
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(jwt.ExpirationMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("name", user.UserName ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new("role", role),
            new("sstamp", user.SecurityStamp ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var responseUser = new UsuarioSesionResponse(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            role,
            user.Activo,
            user.UltimoAcceso,
            user.DocenteId,
            docente);

        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt, responseUser);
    }
}
