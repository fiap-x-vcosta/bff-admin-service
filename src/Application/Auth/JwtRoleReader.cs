using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;

namespace Application.Auth;

public static class JwtRoleReader
{
    public static string? ReadRoleFromLoginBody(byte[] body)
    {
        if (body.Length == 0)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("token", out var tokenEl)
                || tokenEl.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var token = tokenEl.GetString();
            return string.IsNullOrWhiteSpace(token) ? null : ReadRole(token);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string? ReadRole(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(token))
        {
            return null;
        }

        var jwt = handler.ReadJwtToken(token);
        return jwt.Claims.FirstOrDefault(c => c.Type == AdminRoles.RoleClaim)?.Value;
    }
}
