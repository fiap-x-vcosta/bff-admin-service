using Application.Abstractions.Clients;
using Application.Models;
using Domain.Exceptions;
using MediatR;

namespace Application.UseCases.Usuarios;

public sealed record ListarUsuariosQuery(int Limit, string? Cursor, string? Email)
    : IRequest<ListarUsuariosOutcome>;

public sealed class ListarUsuariosQueryHandler(
    IAutenticacaoGateway autenticacao,
    IAssinaturaGateway assinatura,
    IUploadGateway upload) : IRequestHandler<ListarUsuariosQuery, ListarUsuariosOutcome>
{
    public async Task<ListarUsuariosOutcome> Handle(
        ListarUsuariosQuery request,
        CancellationToken cancellationToken)
    {
        var listed = await autenticacao.ListarUsuariosAsync(
            request.Limit,
            request.Cursor,
            request.Email,
            cancellationToken);

        if (listed.Error is not null)
        {
            return new ListarUsuariosOutcome(listed.Error, null);
        }

        var page = listed.Page
            ?? throw new InvalidOperationException("Listagem de usuários sem página.");

        var items = await Task.WhenAll(page.Items.Select(item => EnrichAsync(item, cancellationToken)));

        return new ListarUsuariosOutcome(
            null,
            new UsuarioListDto(
                items,
                page.NextCursor,
                page.PrevCursor,
                page.TotalCount,
                page.TotalPages,
                page.Limit));
    }

    private async Task<UsuarioListItemDto> EnrichAsync(
        AutenticacaoUsuarioItem item,
        CancellationToken cancellationToken)
    {
        var planoTask = OuNuloSeIndisponivelAsync(() => assinatura.ObterPlanoAsync(item.UserId, cancellationToken));
        var bytesTask = OuNuloSeIndisponivelAsync(() => ObterBytesAsync(item.UserId, cancellationToken));
        await Task.WhenAll(planoTask, bytesTask);

        var plano = await planoTask;
        return new UsuarioListItemDto(
            item.UserId,
            item.Email,
            item.Role,
            item.CriadoEm,
            plano?.Nome,
            plano?.MaxUploadMbMes,
            await bytesTask);
    }

    private async Task<long?> ObterBytesAsync(Guid userId, CancellationToken cancellationToken) =>
        await upload.ObterBytesEnviadosNoMesAsync(userId, cancellationToken);

    private static async Task<T?> OuNuloSeIndisponivelAsync<T>(Func<Task<T?>> consulta)
    {
        try
        {
            return await consulta();
        }
        catch (DownstreamUnavailableException)
        {
            return default;
        }
    }
}
