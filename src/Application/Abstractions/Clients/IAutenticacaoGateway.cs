using Application.Models;

namespace Application.Abstractions.Clients;

public interface IAutenticacaoGateway
{
    Task<ProxyResult> LoginAsync(string jsonBody, CancellationToken cancellationToken);

    Task<AutenticacaoListOutcome> ListarUsuariosAsync(
        int limit,
        string? cursor,
        string? email,
        CancellationToken cancellationToken);
}

public sealed record AutenticacaoListOutcome(ProxyResult? Error, AutenticacaoUsuarioPage? Page);
