using Api.Extensions;
using Application.UseCases.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers.Business.Auth;

[ApiController]
[AllowAnonymous]
[Route("")]
public sealed class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("auth/login")]
    public async Task<IActionResult> Login(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellationToken);
        var result = await mediator.Send(new LoginAdminCommand(body), cancellationToken);
        return ProxyActionResult.From(result);
    }
}
