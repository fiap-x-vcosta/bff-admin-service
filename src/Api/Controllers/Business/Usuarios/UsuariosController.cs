using Api.Extensions;
using Application.UseCases.Usuarios;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.Usuarios;

[ApiController]
[Authorize(Policy = AdminPolicies.AdminJwt)]
[Route("usuarios")]
public sealed class UsuariosController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int limit = 20,
        [FromQuery] string? cursor = null,
        [FromQuery] string? email = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new ListarUsuariosQuery(limit, cursor, email), cancellationToken);
        if (result.Error is not null)
        {
            return ProxyActionResult.From(result.Error);
        }

        return Ok(result.Page);
    }

    [HttpPut("{userId:guid}/plano")]
    public async Task<IActionResult> AtribuirPlano(Guid userId, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var result = await mediator.Send(new AtribuirPlanoCommand(userId, body), cancellationToken);
        return ProxyActionResult.From(result);
    }
}
