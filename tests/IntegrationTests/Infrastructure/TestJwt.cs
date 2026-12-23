using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace IntegrationTests.Infrastructure;

public static class TestJwt
{
    private static readonly RSA Rsa = RSA.Create(2048);

    public static string PublicKeyPem { get; } = Rsa.ExportSubjectPublicKeyInfoPem();

    public static string Issue(string role)
    {
        var handler = new JwtSecurityTokenHandler();
        var credentials = new SigningCredentials(
            new RsaSecurityKey(Rsa),
            SecurityAlgorithms.RsaSha256);
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString("D")),
                new Claim("role", role)
            ]),
            Expires = DateTime.UtcNow.AddMinutes(30),
            Issuer = "autenticacao-service",
            Audience = "fiap-x",
            SigningCredentials = credentials
        });
        return handler.WriteToken(token);
    }
}
