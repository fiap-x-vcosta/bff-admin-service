using Application.Abstractions.Clients;
using Application.Models;
using Application.UseCases.Auth;
using Moq;
using UnitTests.Auth;

namespace UnitTests.UseCases;

public sealed class LoginAdminCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenLoginFails_ForwardsStatus()
    {
        var gateway = new Mock<IAutenticacaoGateway>();
        var expected = new ProxyResult(401, "application/json", "{}"u8.ToArray());
        gateway.Setup(g => g.LoginAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var result = await new LoginAdminCommandHandler(gateway.Object)
            .Handle(new LoginAdminCommand("{}"), CancellationToken.None);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task Handle_WhenRoleIsAdmin_ReturnsToken()
    {
        var token = JwtRoleReaderTests.UnsignedJwt("admin");
        var body = System.Text.Encoding.UTF8.GetBytes("{\"token\":\"" + token + "\"}");
        var expected = new ProxyResult(200, "application/json", body);
        var gateway = new Mock<IAutenticacaoGateway>();
        gateway.Setup(g => g.LoginAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var result = await new LoginAdminCommandHandler(gateway.Object)
            .Handle(new LoginAdminCommand("{}"), CancellationToken.None);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task Handle_WhenRoleIsUser_ReturnsForbiddenWithoutToken()
    {
        var token = JwtRoleReaderTests.UnsignedJwt("user");
        var body = System.Text.Encoding.UTF8.GetBytes("{\"token\":\"" + token + "\"}");
        var gateway = new Mock<IAutenticacaoGateway>();
        gateway.Setup(g => g.LoginAsync("{}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(200, "application/json", body));

        var result = await new LoginAdminCommandHandler(gateway.Object)
            .Handle(new LoginAdminCommand("{}"), CancellationToken.None);

        Assert.Equal(403, result.StatusCode);
        Assert.Equal("application/problem+json", result.ContentType);
        var json = System.Text.Encoding.UTF8.GetString(result.Body);
        Assert.DoesNotContain(token, json, StringComparison.Ordinal);
        Assert.Contains("administradores", json, StringComparison.Ordinal);
    }
}
