using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using dotenv.net;
using Microsoft.IdentityModel.Tokens;
using TheApp.Database.Models;

namespace TheApp.Services;

public class JwtService : IJwtService
{
    private readonly IConfiguration _configuration;

    public JwtService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(User user)
    {
        var env = DotEnv.Read();

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(env["KEY"]!)
        );

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256
        );

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email)
        };
        var expiresAtUtc = DateTime.UtcNow.AddHours(
            Convert.ToInt32(env["EXPIRATIONHOURS"]) 
        );
        var token = new JwtSecurityToken(
            issuer: env["ISSUER"],
            audience: env["AUDIENCE"],
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials
        );

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}