using System.Net;
using System.Text;
using System.Text.Json;
using Domain.Exceptions;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;

namespace UnitTests.Clients;

public sealed class GatewayTests
{
    [Fact]
    public async Task AutenticacaoGateway_Login_PostsJson()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"token":"t"}""", Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http, Config());

        var result = await sut.LoginAsync("""{"email":"a"}""", CancellationToken.None);

        Assert.Equal(200, result.StatusCode);
        Assert.Contains("autenticacao/login", handler.Paths[0], StringComparison.Ordinal);
        Assert.Empty(handler.ServiceKeys);
    }

    [Fact]
    public async Task AutenticacaoGateway_LoginNetworkError_ThrowsUnavailable()
    {
        var handler = new StubHandler((_, _) => throw new HttpRequestException("down"));
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http, Config());

        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            sut.LoginAsync("{}", CancellationToken.None));
    }

    [Fact]
    public async Task AutenticacaoGateway_List_SendsServiceKeyAndParsesPage()
    {
        var userId = Guid.NewGuid();
        var payload = JsonSerializer.Serialize(new
        {
            items = new[]
            {
                new { userId, email = "a@teste.com", role = "user", criadoEm = DateTime.UtcNow }
            },
            nextCursor = "n",
            prevCursor = (string?)null,
            totalCount = 1,
            totalPages = 1,
            limit = 20
        });
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http, Config());

        var outcome = await sut.ListarUsuariosAsync(20, "cur sor", "Ana@X", CancellationToken.None);

        Assert.Null(outcome.Error);
        Assert.Equal(userId, outcome.Page!.Items[0].UserId);
        Assert.Equal("n", outcome.Page.NextCursor);
        Assert.Equal("k", Assert.Single(handler.ServiceKeys));
        Assert.Contains("cursor=cur%20sor", handler.Paths[0], StringComparison.Ordinal);
        Assert.Contains("email=Ana%40X", handler.Paths[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task AutenticacaoGateway_List_MinimalPayload_UsesFallbacks()
    {
        var userId = Guid.NewGuid();
        var payload = "{\"items\":[{\"userId\":\"" + userId.ToString("D") + "\",\"email\":null,\"role\":null,\"criadoEm\":\"2026-01-01T00:00:00Z\"}]}";
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http, new ConfigurationBuilder().Build());

        var outcome = await sut.ListarUsuariosAsync(20, "  ", "", CancellationToken.None);

        Assert.Equal(string.Empty, outcome.Page!.Items[0].Email);
        Assert.Equal(string.Empty, outcome.Page.Items[0].Role);
        Assert.Equal(1, outcome.Page.TotalCount);
        Assert.Equal(1, outcome.Page.Limit);
        Assert.Equal(0, outcome.Page.TotalPages);
        Assert.Empty(handler.ServiceKeys);
        Assert.DoesNotContain("cursor=", handler.Paths[0], StringComparison.Ordinal);
        Assert.DoesNotContain("email=", handler.Paths[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task AutenticacaoGateway_ListError_ReturnsProxy()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http, Config());

        var outcome = await sut.ListarUsuariosAsync(0, null, null, CancellationToken.None);

        Assert.Equal(400, outcome.Error!.StatusCode);
        Assert.Null(outcome.Page);
    }

    [Fact]
    public async Task AutenticacaoGateway_ListInvalidJson_ThrowsUnavailable()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://auth/");
        var sut = new AutenticacaoGateway(http, Config());

        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            sut.ListarUsuariosAsync(20, null, null, CancellationToken.None));
    }

    [Fact]
    public async Task AssinaturaGateway_ObterPlano_NotFound_ReturnsNull()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());

        var plano = await sut.ObterPlanoAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(plano);
        Assert.Equal("k", Assert.Single(handler.ServiceKeys));
    }

    [Fact]
    public async Task AssinaturaGateway_ObterPlano_ReadsPlano()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"plano":"minimo","maxUploadMbMes":2048}""", Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());

        var plano = await sut.ObterPlanoAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(plano);
        Assert.Equal("minimo", plano.Nome);
        Assert.Equal(2048, plano.MaxUploadMbMes);
    }

    [Fact]
    public async Task AssinaturaGateway_ObterPlano_WithoutPlanoField_ReturnsNull()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());

        Assert.Null(await sut.ObterPlanoAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task AssinaturaGateway_ObterPlano_Error_ThrowsUnavailable()
    {
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.BadGateway));
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());

        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            sut.ObterPlanoAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task AssinaturaGateway_PlanosAndAtribuicao_ProxyStatus()
    {
        var handler = new StubHandler((request, _) =>
        {
            if (request.Method == HttpMethod.Delete)
            {
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json")
            };
        });
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());
        var userId = Guid.NewGuid();

        Assert.Equal(200, (await sut.ListarPlanosAsync(CancellationToken.None)).StatusCode);
        Assert.Equal(200, (await sut.ObterPlanoPorNomeAsync("minimo", CancellationToken.None)).StatusCode);
        Assert.Equal(200, (await sut.CriarPlanoAsync("{}", CancellationToken.None)).StatusCode);
        Assert.Equal(200, (await sut.AtualizarPlanoAsync("minimo", "{}", CancellationToken.None)).StatusCode);
        Assert.Equal(204, (await sut.ExcluirPlanoAsync("minimo", CancellationToken.None)).StatusCode);
        Assert.Equal(200, (await sut.AtribuirPlanoAsync(userId, """{"plano":"padrao"}""", CancellationToken.None)).StatusCode);
        Assert.Equal(6, handler.ServiceKeys.Count);
        Assert.Contains(handler.Paths, p => p.Contains($"assinaturas/{userId:D}", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AssinaturaGateway_ProxyNetworkError_ThrowsUnavailable()
    {
        var handler = new StubHandler((_, _) => throw new HttpRequestException("down"));
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());

        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            sut.ListarPlanosAsync(CancellationToken.None));
    }

    [Fact]
    public async Task AssinaturaGateway_ObterPlano_SemVolume_MantemPlano()
    {
        // Arrange
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"plano":"minimo"}""", Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://assinatura/");
        var sut = new AssinaturaGateway(http, Config());

        // Act
        var plano = await sut.ObterPlanoAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        Assert.NotNull(plano);
        Assert.Null(plano.MaxUploadMbMes);
    }

    [Fact]
    public async Task UploadGateway_ObterBytes_LeOMesCorrente()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new StubHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"meses":[{"mes":"2026-02","bytesEnviados":5368709120}]}""",
                Encoding.UTF8,
                "application/json")
        });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http, Config());

        // Act
        var bytes = await sut.ObterBytesEnviadosNoMesAsync(userId, CancellationToken.None);

        // Assert
        Assert.Equal(5368709120, bytes);
        Assert.Equal($"/system/upload/usuarios/{userId:D}/uso?meses=1", Assert.Single(handler.Paths));
        Assert.Equal("k", Assert.Single(handler.ServiceKeys));
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "{}")]
    [InlineData(HttpStatusCode.OK, """{"meses":[]}""")]
    [InlineData(HttpStatusCode.OK, "nao-json")]
    public async Task UploadGateway_RespostaInutilizavel_LancaIndisponivel(HttpStatusCode statusCode, string body)
    {
        // Arrange
        var handler = new StubHandler((_, _) => new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        });
        using var http = CreateClient(handler, "http://upload/");
        var sut = new UploadGateway(http, new ConfigurationBuilder().Build());

        // Act / Assert
        await Assert.ThrowsAsync<DownstreamUnavailableException>(() =>
            sut.ObterBytesEnviadosNoMesAsync(Guid.NewGuid(), CancellationToken.None));
        Assert.Empty(handler.ServiceKeys);
    }

    private static IConfiguration Config() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ServiceAuth:Key"] = "k" })
            .Build();

    private static HttpClient CreateClient(HttpMessageHandler handler, string baseAddress)
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri(baseAddress) };
        return http;
    }

    private sealed class StubHandler(
        Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];

        public List<string> ServiceKeys { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Paths.Add(request.RequestUri?.PathAndQuery ?? string.Empty);
            if (request.Headers.TryGetValues("X-Service-Key", out var values))
            {
                ServiceKeys.AddRange(values);
            }

            return Task.FromResult(respond(request, cancellationToken));
        }
    }
}
