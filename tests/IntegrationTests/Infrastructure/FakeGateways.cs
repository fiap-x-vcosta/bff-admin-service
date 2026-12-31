using Application.Abstractions.Clients;
using Application.Models;

namespace IntegrationTests.Infrastructure;

public sealed class FakeAutenticacaoGateway : IAutenticacaoGateway
{
    public ProxyResult LoginResult { get; set; } =
        new(200, "application/json", """{"token":"unused"}"""u8.ToArray());

    public AutenticacaoListOutcome ListOutcome { get; set; } =
        new(
            null,
            new AutenticacaoUsuarioPage(
                [new AutenticacaoUsuarioItem(Guid.Parse("11111111-1111-1111-1111-111111111111"), "user@teste.com", "user", DateTime.UtcNow)],
                null,
                null,
                1,
                1,
                20));

    public Task<ProxyResult> LoginAsync(string jsonBody, CancellationToken cancellationToken) =>
        Task.FromResult(LoginResult);

    public Task<AutenticacaoListOutcome> ListarUsuariosAsync(
        int limit,
        string? cursor,
        string? email,
        CancellationToken cancellationToken) =>
        Task.FromResult(ListOutcome);
}

public sealed class FakeAssinaturaGateway : IAssinaturaGateway
{
    public string? Plano { get; set; } = "minimo";

    public bool FailLimites { get; set; }

    public ProxyResult PlanosResult { get; set; } =
        new(200, "application/json", """[{"nome":"minimo"}]"""u8.ToArray());

    public ProxyResult AtribuirResult { get; set; } =
        new(200, "application/json", """{"plano":"padrao"}"""u8.ToArray());

    public Task<PlanoVigente?> ObterPlanoAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (FailLimites)
        {
            throw new Domain.Exceptions.DownstreamUnavailableException("limites fora");
        }

        return Task.FromResult(Plano is null ? null : new PlanoVigente(Plano, 2048));
    }

    public Task<ProxyResult> ListarPlanosAsync(CancellationToken cancellationToken) =>
        Task.FromResult(PlanosResult);

    public Task<ProxyResult> ObterPlanoPorNomeAsync(string nome, CancellationToken cancellationToken) =>
        Task.FromResult(PlanosResult);

    public Task<ProxyResult> CriarPlanoAsync(string jsonBody, CancellationToken cancellationToken) =>
        Task.FromResult(new ProxyResult(201, "application/json", """{"nome":"novo"}"""u8.ToArray()));

    public Task<ProxyResult> AtualizarPlanoAsync(string nome, string jsonBody, CancellationToken cancellationToken) =>
        Task.FromResult(PlanosResult);

    public Task<ProxyResult> ExcluirPlanoAsync(string nome, CancellationToken cancellationToken) =>
        Task.FromResult(new ProxyResult(204, null, []));

    public Task<ProxyResult> AtribuirPlanoAsync(Guid userId, string jsonBody, CancellationToken cancellationToken) =>
        Task.FromResult(AtribuirResult);
}

public sealed class FakeUploadGateway : IUploadGateway
{
    public Task<long> ObterBytesEnviadosNoMesAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(1048576L);
}
