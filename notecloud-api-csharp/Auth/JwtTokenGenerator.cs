using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using NoteCloud.Security;
using NoteCloud.Users;

namespace NoteCloud.Auth;

public class JwtTokenGenerator(IOptions<JwtOptions> options)
{
    private readonly JwtOptions jwt = options.Value;

    public (string Token, DateTime ExpiresAt) Generate(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new(ClaimTypes.Email, user.Email)
        };
        claims.AddRange(user.Permissions.Select(p => new Claim(Permissions.ClaimType, p)));

        var expiresAt = DateTime.UtcNow.AddMinutes(jwt.AccessTokenLifetimeMinutes);
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(jwt.Issuer, jwt.Audience, claims, expires: expiresAt, signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
