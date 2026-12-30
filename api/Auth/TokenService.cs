using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace VetClinic.Api.Auth;

public class TokenService
{
    public const string Issuer = "bluepaws-api";
    public const string Audience = "bluepaws-admin";
    public static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshLifetime = TimeSpan.FromHours(8);

    public SymmetricSecurityKey Key { get; }

    public TokenService(IConfiguration config, IHostEnvironment environment)
    {
        var configured = config["Jwt:Key"];
        if (!string.IsNullOrEmpty(configured))
        {
            var bytes = Encoding.UTF8.GetBytes(configured);
            if (bytes.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
            Key = new SymmetricSecurityKey(bytes);
        }
        else if (environment.IsDevelopment())
        {
            // A new key each start. Signed-in browsers simply fetch a new access token.
            Key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        }
        else
        {
            throw new InvalidOperationException("Set Jwt:Key (at least 32 random characters) outside Development.");
        }
    }

    public string CreateAccessToken(User user) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = Issuer,
        Audience = Audience,
        Subject = new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim("name", user.Username),
            new Claim("role", user.Role)
        ]),
        Expires = DateTime.UtcNow.Add(AccessLifetime),
        SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256)
    });

    public static string NewRefreshToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
