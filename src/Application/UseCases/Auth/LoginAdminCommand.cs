using System.Text;
using Application.Abstractions.Clients;
using Application.Auth;
using Application.Models;
using MediatR;

namespace Application.UseCases.Auth;

public sealed record LoginAdminCommand(string JsonBody) : IRequest<ProxyResult>;

public sealed class LoginAdminCommandHandler(IAutenticacaoGateway gateway)
    : IRequestHandler<LoginAdminCommand, ProxyResult>
{
    private static readonly byte[] ForbiddenBody = Encoding.UTF8.GetBytes(
        """
        {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.4","title":"Forbidden","status":403,"detail":"Acesso restrito a administradores."}
        """);

    public async Task<ProxyResult> Handle(LoginAdminCommand request, CancellationToken cancellationToken)
    {
        var result = await gateway.LoginAsync(request.JsonBody, cancellationToken);
        if (!result.IsSuccessStatusCode)
        {
            return result;
        }

        var role = JwtRoleReader.ReadRoleFromLoginBody(result.Body);
        if (!string.Equals(role, AdminRoles.Admin, StringComparison.Ordinal))
        {
            return new ProxyResult(403, "application/problem+json", ForbiddenBody);
        }

        return result;
    }
}
