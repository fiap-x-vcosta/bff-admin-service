using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Usuarios;

public sealed record AtribuirPlanoCommand(Guid UserId, string JsonBody) : IRequest<ProxyResult>;

public sealed class AtribuirPlanoCommandHandler(IAssinaturaGateway gateway)
    : IRequestHandler<AtribuirPlanoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(AtribuirPlanoCommand request, CancellationToken cancellationToken) =>
        gateway.AtribuirPlanoAsync(request.UserId, request.JsonBody, cancellationToken);
}
