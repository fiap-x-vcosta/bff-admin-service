using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Clients;
using Application.Models;
using BuildingBlocks.Http.Auth;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Clients;

public sealed class AssinaturaGateway(HttpClient http, IConfiguration configuration) : IAssinaturaGateway
{
    public async Task<PlanoVigente?> ObterPlanoAsync(Guid userId, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"system/assinatura/limites/{userId:D}");
            ApplyServiceKey(request);

            using var response = await http.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new DownstreamUnavailableException(
                    $"Limites indisponíveis para o usuário {userId:D}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("plano", out var planoEl)
                || planoEl.GetString() is not { } nome)
            {
                return null;
            }

            int? maxUploadMbMes = document.RootElement.TryGetProperty("maxUploadMbMes", out var volumeEl)
                ? volumeEl.GetInt32()
                : null;
            return new PlanoVigente(nome, maxUploadMbMes);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (DownstreamUnavailableException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new DownstreamUnavailableException($"Limites indisponíveis para o usuário {userId:D}.");
        }
    }

    public Task<ProxyResult> ListarPlanosAsync(CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, "system/assinatura/planos", null, cancellationToken);

    public Task<ProxyResult> ObterPlanoPorNomeAsync(string nome, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Get, $"system/assinatura/planos/{Uri.EscapeDataString(nome)}", null, cancellationToken);

    public Task<ProxyResult> CriarPlanoAsync(string jsonBody, CancellationToken cancellationToken) =>
        SendAsync(HttpMethod.Post, "system/assinatura/planos", jsonBody, cancellationToken);

    public Task<ProxyResult> AtualizarPlanoAsync(
        string nome,
        string jsonBody,
        CancellationToken cancellationToken) =>
        SendAsync(
            HttpMethod.Put,
            $"system/assinatura/planos/{Uri.EscapeDataString(nome)}",
            jsonBody,
            cancellationToken);

    public Task<ProxyResult> ExcluirPlanoAsync(string nome, CancellationToken cancellationToken) =>
        SendAsync(
            HttpMethod.Delete,
            $"system/assinatura/planos/{Uri.EscapeDataString(nome)}",
            null,
            cancellationToken);

    public Task<ProxyResult> AtribuirPlanoAsync(
        Guid userId,
        string jsonBody,
        CancellationToken cancellationToken) =>
        SendAsync(
            HttpMethod.Put,
            $"system/assinatura/assinaturas/{userId:D}",
            jsonBody,
            cancellationToken);

    private async Task<ProxyResult> SendAsync(
        HttpMethod method,
        string path,
        string? jsonBody,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            ApplyServiceKey(request);
            if (jsonBody is not null)
            {
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            }

            return await HttpProxy.SendAsync(http, request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw new DownstreamUnavailableException("Assinatura indisponível.");
        }
    }

    private void ApplyServiceKey(HttpRequestMessage request)
    {
        var key = configuration["ServiceAuth:Key"];
        if (!string.IsNullOrWhiteSpace(key))
        {
            request.Headers.TryAddWithoutValidation(ServiceKeyAuthorizeAttribute.HeaderName, key);
        }
    }
}
