namespace Application.Abstractions.Clients;

public interface IUploadGateway
{
    Task<long> ObterBytesEnviadosNoMesAsync(Guid userId, CancellationToken cancellationToken);
}
