using System.Net;
using IntegrationTests.Infrastructure;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class CorsTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task Preflight_FromAdminOrigin_AllowsPut()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/bff-admin/planos/minimo");
        request.Headers.TryAddWithoutValidation("Origin", "https://admin.vcosta-fiap.online");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "PUT");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "authorization,content-type");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Equal("https://admin.vcosta-fiap.online", Assert.Single(origins));
    }

    [Fact]
    public async Task Preflight_FromLocalhost_DoesNotAllowOrigin()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/bff-admin/health");
        request.Headers.TryAddWithoutValidation("Origin", "http://localhost:5174");
        request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Get_WithAllowedOrigin_EchoesAllowOrigin()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/bff-admin/health");
        request.Headers.TryAddWithoutValidation("Origin", "https://admin.vcosta-fiap.online");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins));
        Assert.Equal("https://admin.vcosta-fiap.online", Assert.Single(origins));
    }
}
