using System.Text;
using Api.Controllers.Business.Auth;
using Api.Controllers.Business.Planos;
using Api.Controllers.Business.Usuarios;
using Application.Models;
using Application.UseCases.Auth;
using Application.UseCases.Planos;
using Application.UseCases.Usuarios;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace UnitTests.Api;

public sealed class ControllerTests
{
    [Fact]
    public async Task AuthController_Login_ProxiesBody()
    {
        var mediator = new Mock<IMediator>();
        var expected = new ProxyResult(200, "application/json", "{}"u8.ToArray());
        mediator.Setup(m => m.Send(It.IsAny<LoginAdminCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var sut = new AuthController(mediator.Object)
        {
            ControllerContext = JsonContext("""{"email":"a"}""")
        };

        var result = await sut.Login(CancellationToken.None);

        Assert.NotNull(result);
        mediator.Verify(m => m.Send(
            It.Is<LoginAdminCommand>(c => c.JsonBody.Contains("email", StringComparison.Ordinal)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UsuariosController_List_ReturnsPageOrError()
    {
        var mediator = new Mock<IMediator>();
        var page = new UsuarioListDto([], null, null, 0, 0, 20);
        mediator.Setup(m => m.Send(It.IsAny<ListarUsuariosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListarUsuariosOutcome(null, page));
        var sut = new UsuariosController(mediator.Object);

        var ok = await sut.List(20, null, null, CancellationToken.None);
        Assert.IsType<OkObjectResult>(ok);

        var error = new ProxyResult(400, "application/json", "{}"u8.ToArray());
        mediator.Setup(m => m.Send(It.IsAny<ListarUsuariosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListarUsuariosOutcome(error, null));

        var proxied = await sut.List(0, null, null, CancellationToken.None);
        Assert.NotNull(proxied);
    }

    [Fact]
    public async Task UsuariosController_Atribuir_ProxiesBody()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<AtribuirPlanoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(200, "application/json", "{}"u8.ToArray()));
        var userId = Guid.NewGuid();
        var sut = new UsuariosController(mediator.Object)
        {
            ControllerContext = JsonContext("""{"plano":"padrao"}""")
        };

        Assert.NotNull(await sut.AtribuirPlano(userId, CancellationToken.None));
        mediator.Verify(m => m.Send(
            It.Is<AtribuirPlanoCommand>(c => c.UserId == userId && c.JsonBody.Contains("padrao", StringComparison.Ordinal)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PlanosController_DelegatesAllVerbs()
    {
        var mediator = new Mock<IMediator>();
        var expected = new ProxyResult(200, "application/json", "[]"u8.ToArray());
        mediator.Setup(m => m.Send(It.IsAny<ListarPlanosQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        mediator.Setup(m => m.Send(It.IsAny<ObterPlanoQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        mediator.Setup(m => m.Send(It.IsAny<CriarPlanoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        mediator.Setup(m => m.Send(It.IsAny<AtualizarPlanoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        mediator.Setup(m => m.Send(It.IsAny<ExcluirPlanoCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProxyResult(204, null, []));

        var sut = new PlanosController(mediator.Object)
        {
            ControllerContext = JsonContext("{}")
        };

        Assert.NotNull(await sut.Listar(CancellationToken.None));
        Assert.NotNull(await sut.Obter("minimo", CancellationToken.None));
        sut.ControllerContext = JsonContext("{}");
        Assert.NotNull(await sut.Criar(CancellationToken.None));
        sut.ControllerContext = JsonContext("{}");
        Assert.NotNull(await sut.Atualizar("minimo", CancellationToken.None));
        Assert.NotNull(await sut.Excluir("minimo", CancellationToken.None));
    }

    private static ControllerContext JsonContext(string json) =>
        new()
        {
            HttpContext = new DefaultHttpContext
            {
                Request = { Body = new MemoryStream(Encoding.UTF8.GetBytes(json)) }
            }
        };
}
