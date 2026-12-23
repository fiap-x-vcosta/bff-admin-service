using Api.Extensions;
using Application.UseCases.Planos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.Planos;

[ApiController]
[Authorize(Policy = AdminPolicies.AdminJwt)]
[Route("planos")]
public sealed class PlanosController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ListarPlanosQuery(), cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpGet("{nome}")]
    public async Task<IActionResult> Obter(string nome, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ObterPlanoQuery(nome), cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpPost]
    public async Task<IActionResult> Criar(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var result = await mediator.Send(new CriarPlanoCommand(body), cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpPut("{nome}")]
    public async Task<IActionResult> Atualizar(string nome, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var result = await mediator.Send(new AtualizarPlanoCommand(nome, body), cancellationToken);
        return ProxyActionResult.From(result);
    }

    [HttpDelete("{nome}")]
    public async Task<IActionResult> Excluir(string nome, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ExcluirPlanoCommand(nome), cancellationToken);
        return ProxyActionResult.From(result);
    }
}
