using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Application.Abstractions.Clients;
using Application.Models;
using BuildingBlocks.Http.Auth;
using Domain.Exceptions;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Clients;

public sealed class AutenticacaoGateway(HttpClient http, IConfiguration configuration) : IAutenticacaoGateway
{
    public async Task<ProxyResult> LoginAsync(string jsonBody, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "autenticacao/login");
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            return await HttpProxy.SendAsync(http, request, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            throw new DownstreamUnavailableException("Autenticação indisponível no login.");
        }
    }

    public async Task<AutenticacaoListOutcome> ListarUsuariosAsync(
        int limit,
        string? cursor,
        string? email,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = new List<string> { $"limit={limit}" };
            if (!string.IsNullOrWhiteSpace(cursor))
            {
                query.Add($"cursor={Uri.EscapeDataString(cursor)}");
            }

            if (!string.IsNullOrWhiteSpace(email))
            {
                query.Add($"email={Uri.EscapeDataString(email)}");
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                "system/autenticacao/usuarios?" + string.Join('&', query));
            ApplyServiceKey(request);

            var result = await HttpProxy.SendAsync(http, request, cancellationToken);
            if (!result.IsSuccessStatusCode)
            {
                return new AutenticacaoListOutcome(result, null);
            }

            return new AutenticacaoListOutcome(null, ParsePage(result.Body));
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
            throw new DownstreamUnavailableException("Autenticação indisponível na listagem de usuários.");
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

    private static AutenticacaoUsuarioPage ParsePage(byte[] body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        if (!root.TryGetProperty("items", out var itemsEl) || itemsEl.ValueKind != JsonValueKind.Array)
        {
            throw new DownstreamUnavailableException("Resposta de listagem de usuários inválida.");
        }

        var items = new List<AutenticacaoUsuarioItem>();
        foreach (var el in itemsEl.EnumerateArray())
        {
            items.Add(new AutenticacaoUsuarioItem(
                el.GetProperty("userId").GetGuid(),
                el.GetProperty("email").GetString() ?? string.Empty,
                el.GetProperty("role").GetString() ?? string.Empty,
                el.GetProperty("criadoEm").GetDateTime()));
        }

        string? nextCursor = ReadOptionalString(root, "nextCursor");
        string? prevCursor = ReadOptionalString(root, "prevCursor");
        var totalCount = root.TryGetProperty("totalCount", out var totalEl) && totalEl.TryGetInt32(out var total)
            ? total
            : items.Count;
        var limit = root.TryGetProperty("limit", out var limitEl) && limitEl.TryGetInt32(out var lim)
            ? lim
            : items.Count;
        var totalPages = root.TryGetProperty("totalPages", out var pagesEl) && pagesEl.TryGetInt32(out var pages)
            ? pages
            : 0;

        return new AutenticacaoUsuarioPage(items, nextCursor, prevCursor, totalCount, totalPages, limit);
    }

    private static string? ReadOptionalString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return el.GetString();
    }
}
