using Application.Abstractions.Clients;
using Application.Models;
using MediatR;

namespace Application.UseCases.Planos;

public sealed record ListarPlanosQuery : IRequest<ProxyResult>;

public sealed record ObterPlanoQuery(string Nome) : IRequest<ProxyResult>;

public sealed record CriarPlanoCommand(string JsonBody) : IRequest<ProxyResult>;

public sealed record AtualizarPlanoCommand(string Nome, string JsonBody) : IRequest<ProxyResult>;

public sealed record ExcluirPlanoCommand(string Nome) : IRequest<ProxyResult>;

public sealed class ListarPlanosQueryHandler(IAssinaturaGateway gateway)
    : IRequestHandler<ListarPlanosQuery, ProxyResult>
{
    public Task<ProxyResult> Handle(ListarPlanosQuery request, CancellationToken cancellationToken) =>
        gateway.ListarPlanosAsync(cancellationToken);
}

public sealed class ObterPlanoQueryHandler(IAssinaturaGateway gateway)
    : IRequestHandler<ObterPlanoQuery, ProxyResult>
{
    public Task<ProxyResult> Handle(ObterPlanoQuery request, CancellationToken cancellationToken) =>
        gateway.ObterPlanoPorNomeAsync(request.Nome, cancellationToken);
}

public sealed class CriarPlanoCommandHandler(IAssinaturaGateway gateway)
    : IRequestHandler<CriarPlanoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(CriarPlanoCommand request, CancellationToken cancellationToken) =>
        gateway.CriarPlanoAsync(request.JsonBody, cancellationToken);
}

public sealed class AtualizarPlanoCommandHandler(IAssinaturaGateway gateway)
    : IRequestHandler<AtualizarPlanoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(AtualizarPlanoCommand request, CancellationToken cancellationToken) =>
        gateway.AtualizarPlanoAsync(request.Nome, request.JsonBody, cancellationToken);
}

public sealed class ExcluirPlanoCommandHandler(IAssinaturaGateway gateway)
    : IRequestHandler<ExcluirPlanoCommand, ProxyResult>
{
    public Task<ProxyResult> Handle(ExcluirPlanoCommand request, CancellationToken cancellationToken) =>
        gateway.ExcluirPlanoAsync(request.Nome, cancellationToken);
}
