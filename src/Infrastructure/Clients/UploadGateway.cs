using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.Clients;
using BuildingBlocks.Http.Auth;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Clients;

public sealed class UploadGateway(HttpClient http, IConfiguration configuration) : IUploadGateway
{
    public async Task<long> ObterBytesEnviadosNoMesAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"system/upload/usuarios/{userId:D}/uso?meses=1");
            var key = configuration["ServiceAuth:Key"];
            if (!string.IsNullOrWhiteSpace(key))
            {
                request.Headers.TryAddWithoutValidation(ServiceKeyAuthorizeAttribute.HeaderName, key);
            }

            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            return body.GetProperty("meses")[0].GetProperty("bytesEnviados").GetInt64();
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DownstreamUnavailableException($"Uso indisponível para o usuário {userId:D}.");
        }
    }
}
