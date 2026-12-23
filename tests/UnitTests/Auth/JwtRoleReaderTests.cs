using Application.Auth;

namespace UnitTests.Auth;

public sealed class JwtRoleReaderTests
{
    [Fact]
    public void ReadRoleFromLoginBody_AdminToken_ReturnsAdmin()
    {
        var token = UnsignedJwt("admin");
        var body = System.Text.Encoding.UTF8.GetBytes("{\"token\":\"" + token + "\"}");

        Assert.Equal("admin", JwtRoleReader.ReadRoleFromLoginBody(body));
    }

    [Fact]
    public void ReadRoleFromLoginBody_MissingToken_ReturnsNull()
    {
        Assert.Null(JwtRoleReader.ReadRoleFromLoginBody("{}"u8.ToArray()));
        Assert.Null(JwtRoleReader.ReadRoleFromLoginBody([]));
        Assert.Null(JwtRoleReader.ReadRoleFromLoginBody("nao-json"u8.ToArray()));
    }

    [Fact]
    public void ReadRole_InvalidToken_ReturnsNull()
    {
        Assert.Null(JwtRoleReader.ReadRole("abc"));
    }

    [Fact]
    public void ReadRoleFromLoginBody_BlankOrNonStringToken_ReturnsNull()
    {
        Assert.Null(JwtRoleReader.ReadRoleFromLoginBody("""{"token":""}"""u8.ToArray()));
        Assert.Null(JwtRoleReader.ReadRoleFromLoginBody("""{"token":1}"""u8.ToArray()));
    }

    [Fact]
    public void ReadRole_WithoutRoleClaim_ReturnsNull()
    {
        static string B64(string json) =>
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        var token = $"{B64("""{"alg":"none"}""")}.{B64("""{"sub":"x"}""")}.sig";
        Assert.Null(JwtRoleReader.ReadRole(token));
    }

    internal static string UnsignedJwt(string role)
    {
        static string B64(string json) =>
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');

        return $"{B64("""{"alg":"none"}""")}.{B64("{\"role\":\"" + role + "\"}")}.sig";
    }
}
