using Application.Models;

namespace Application.Abstractions.Clients;

public interface IAssinaturaGateway
{
    Task<PlanoVigente?> ObterPlanoAsync(Guid userId, CancellationToken cancellationToken);

    Task<ProxyResult> ListarPlanosAsync(CancellationToken cancellationToken);

    Task<ProxyResult> ObterPlanoPorNomeAsync(string nome, CancellationToken cancellationToken);

    Task<ProxyResult> CriarPlanoAsync(string jsonBody, CancellationToken cancellationToken);

    Task<ProxyResult> AtualizarPlanoAsync(string nome, string jsonBody, CancellationToken cancellationToken);

    Task<ProxyResult> ExcluirPlanoAsync(string nome, CancellationToken cancellationToken);

    Task<ProxyResult> AtribuirPlanoAsync(Guid userId, string jsonBody, CancellationToken cancellationToken);
}
