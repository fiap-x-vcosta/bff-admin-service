using Application.Abstractions.Clients;
using Application.Models;
using Application.UseCases.Usuarios;
using Domain.Exceptions;
using Moq;

namespace UnitTests.UseCases;

public sealed class ListarUsuariosQueryHandlerTests
{
    [Fact]
    public async Task Handle_WhenAutenticacaoFails_ReturnsError()
    {
        var error = new ProxyResult(400, "application/json", "{}"u8.ToArray());
        var autenticacao = new Mock<IAutenticacaoGateway>();
        autenticacao.Setup(a => a.ListarUsuariosAsync(20, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutenticacaoListOutcome(error, null));

        var result = await new ListarUsuariosQueryHandler(autenticacao.Object, Mock.Of<IAssinaturaGateway>(), Mock.Of<IUploadGateway>())
            .Handle(new ListarUsuariosQuery(20, null, null), CancellationToken.None);

        Assert.Same(error, result.Error);
        Assert.Null(result.Page);
    }

    [Fact]
    public async Task Handle_EnriquecePlanoEUso_FalhaDeUmNaoAfetaOOutro()
    {
        var userOk = Guid.NewGuid();
        var userFail = Guid.NewGuid();
        var page = new AutenticacaoUsuarioPage(
            [
                new AutenticacaoUsuarioItem(userOk, "a@teste.com", "user", DateTime.UtcNow),
                new AutenticacaoUsuarioItem(userFail, "b@teste.com", "admin", DateTime.UtcNow)
            ],
            "next",
            "prev",
            2,
            1,
            20);

        var autenticacao = new Mock<IAutenticacaoGateway>();
        autenticacao.Setup(a => a.ListarUsuariosAsync(20, "c", "ana", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutenticacaoListOutcome(null, page));

        var assinatura = new Mock<IAssinaturaGateway>();
        assinatura.Setup(s => s.ObterPlanoAsync(userOk, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlanoVigente("padrao", 20480));
        assinatura.Setup(s => s.ObterPlanoAsync(userFail, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DownstreamUnavailableException("fora"));

        var upload = new Mock<IUploadGateway>();
        upload.Setup(u => u.ObterBytesEnviadosNoMesAsync(userOk, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DownstreamUnavailableException("fora"));
        upload.Setup(u => u.ObterBytesEnviadosNoMesAsync(userFail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(42);

        var result = await new ListarUsuariosQueryHandler(autenticacao.Object, assinatura.Object, upload.Object)
            .Handle(new ListarUsuariosQuery(20, "c", "ana"), CancellationToken.None);

        Assert.Null(result.Error);
        Assert.Equal(userOk, result.Page!.Items[0].UserId);
        Assert.Equal("a@teste.com", result.Page.Items[0].Email);
        Assert.Equal("user", result.Page.Items[0].Role);
        Assert.Equal("padrao", result.Page.Items[0].Plano);
        Assert.Equal(20480, result.Page.Items[0].MaxUploadMbMes);
        Assert.Null(result.Page.Items[0].BytesEnviadosMes);
        Assert.Equal(userFail, result.Page.Items[1].UserId);
        Assert.Null(result.Page.Items[1].Plano);
        Assert.Null(result.Page.Items[1].MaxUploadMbMes);
        Assert.Equal(42, result.Page.Items[1].BytesEnviadosMes);
        Assert.Equal("next", result.Page.NextCursor);
        Assert.Equal("prev", result.Page.PrevCursor);
        Assert.Equal(2, result.Page.TotalCount);
        Assert.Equal(1, result.Page.TotalPages);
        Assert.Equal(20, result.Page.Limit);
        Assert.NotEqual(default, result.Page.Items[0].CriadoEm);
    }

    [Fact]
    public async Task Handle_WhenPageMissing_Throws()
    {
        var autenticacao = new Mock<IAutenticacaoGateway>();
        autenticacao.Setup(a => a.ListarUsuariosAsync(20, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutenticacaoListOutcome(null, null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new ListarUsuariosQueryHandler(autenticacao.Object, Mock.Of<IAssinaturaGateway>(), Mock.Of<IUploadGateway>())
                .Handle(new ListarUsuariosQuery(20, null, null), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenCancelled_Rethrows()
    {
        var userId = Guid.NewGuid();
        var page = new AutenticacaoUsuarioPage(
            [new AutenticacaoUsuarioItem(userId, "a@teste.com", "user", DateTime.UtcNow)],
            null,
            null,
            1,
            1,
            20);
        var autenticacao = new Mock<IAutenticacaoGateway>();
        autenticacao.Setup(a => a.ListarUsuariosAsync(20, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AutenticacaoListOutcome(null, page));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var assinatura = new Mock<IAssinaturaGateway>();
        assinatura.Setup(s => s.ObterPlanoAsync(userId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            new ListarUsuariosQueryHandler(autenticacao.Object, assinatura.Object, Mock.Of<IUploadGateway>())
                .Handle(new ListarUsuariosQuery(20, null, null), cts.Token));
    }
}
