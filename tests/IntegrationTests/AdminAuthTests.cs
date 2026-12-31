using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using IntegrationTests.Infrastructure;

namespace IntegrationTests;

[Collection(nameof(IntegrationFixture))]
public sealed class AdminAuthTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task Usuarios_WithoutJwt_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/bff-admin/usuarios");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Planos_WithUserRole_ReturnsForbidden()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Issue("user"));

        var response = await client.GetAsync("/bff-admin/planos");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithAdminToken_ReturnsToken()
    {
        var token = TestJwt.Issue("admin");
        factory.Autenticacao.LoginResult = new(
            200,
            "application/json",
            Encoding.UTF8.GetBytes("{\"token\":\"" + token + "\"}"));
        var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/bff-admin/auth/login",
            new StringContent("""{"email":"admin@teste.com","senha":"x"}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(token, document.RootElement.GetProperty("token").GetString());
    }

    [Fact]
    public async Task Login_WithUserToken_ReturnsForbiddenWithoutToken()
    {
        var token = TestJwt.Issue("user");
        factory.Autenticacao.LoginResult = new(
            200,
            "application/json",
            Encoding.UTF8.GetBytes("{\"token\":\"" + token + "\"}"));
        var client = factory.CreateClient();

        var response = await client.PostAsync(
            "/bff-admin/auth/login",
            new StringContent("""{"email":"user@teste.com","senha":"x"}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(token, body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Usuarios_WithAdminJwt_ReturnsPlano()
    {
        factory.Assinatura.FailLimites = false;
        factory.Assinatura.Plano = "padrao";
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Issue("admin"));

        var response = await client.GetAsync("/bff-admin/usuarios");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var item = document.RootElement.GetProperty("items")[0];
        Assert.Equal("padrao", item.GetProperty("plano").GetString());
        Assert.Equal(2048, item.GetProperty("maxUploadMbMes").GetInt32());
        Assert.Equal(1048576, item.GetProperty("bytesEnviadosMes").GetInt64());
    }

    [Fact]
    public async Task Usuarios_WhenLimitesFail_ReturnsPlanoNull()
    {
        factory.Assinatura.FailLimites = true;
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Issue("admin"));

        var response = await client.GetAsync("/bff-admin/usuarios");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("items")[0].GetProperty("plano").ValueKind);
        factory.Assinatura.FailLimites = false;
    }

    [Fact]
    public async Task AtribuirPlano_WithAdminJwt_ProxiesAssinatura()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Issue("admin"));

        var response = await client.PutAsync(
            $"/bff-admin/usuarios/{Guid.NewGuid():D}/plano",
            new StringContent("""{"plano":"padrao"}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
