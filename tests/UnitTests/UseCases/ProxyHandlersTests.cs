using Application.Abstractions.Clients;
using Application.Models;
using Application.UseCases.Planos;
using Application.UseCases.Usuarios;
using Moq;

namespace UnitTests.UseCases;

public sealed class ProxyHandlersTests
{
    [Fact]
    public async Task PlanosAndAtribuicao_DelegateToGateway()
    {
        var expected = new ProxyResult(200, "application/json", "[]"u8.ToArray());
        var gateway = new Mock<IAssinaturaGateway>();
        gateway.Setup(g => g.ListarPlanosAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        gateway.Setup(g => g.ObterPlanoPorNomeAsync("minimo", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        gateway.Setup(g => g.CriarPlanoAsync("{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        gateway.Setup(g => g.AtualizarPlanoAsync("minimo", "{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        gateway.Setup(g => g.ExcluirPlanoAsync("minimo", It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var userId = Guid.NewGuid();
        gateway.Setup(g => g.AtribuirPlanoAsync(userId, "{}", It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        Assert.Same(expected, await new ListarPlanosQueryHandler(gateway.Object)
            .Handle(new ListarPlanosQuery(), CancellationToken.None));
        Assert.Same(expected, await new ObterPlanoQueryHandler(gateway.Object)
            .Handle(new ObterPlanoQuery("minimo"), CancellationToken.None));
        Assert.Same(expected, await new CriarPlanoCommandHandler(gateway.Object)
            .Handle(new CriarPlanoCommand("{}"), CancellationToken.None));
        Assert.Same(expected, await new AtualizarPlanoCommandHandler(gateway.Object)
            .Handle(new AtualizarPlanoCommand("minimo", "{}"), CancellationToken.None));
        Assert.Same(expected, await new ExcluirPlanoCommandHandler(gateway.Object)
            .Handle(new ExcluirPlanoCommand("minimo"), CancellationToken.None));
        Assert.Same(expected, await new AtribuirPlanoCommandHandler(gateway.Object)
            .Handle(new AtribuirPlanoCommand(userId, "{}"), CancellationToken.None));
    }
}
