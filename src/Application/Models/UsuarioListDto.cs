namespace Application.Models;

public sealed record UsuarioListDto(
    IReadOnlyList<UsuarioListItemDto> Items,
    string? NextCursor,
    string? PrevCursor,
    int TotalCount,
    int TotalPages,
    int Limit);

public sealed record UsuarioListItemDto(
    Guid UserId,
    string Email,
    string Role,
    DateTime CriadoEm,
    string? Plano,
    int? MaxUploadMbMes,
    long? BytesEnviadosMes);

public sealed record PlanoVigente(string Nome, int? MaxUploadMbMes);

public sealed record AutenticacaoUsuarioPage(
    IReadOnlyList<AutenticacaoUsuarioItem> Items,
    string? NextCursor,
    string? PrevCursor,
    int TotalCount,
    int TotalPages,
    int Limit);

public sealed record AutenticacaoUsuarioItem(
    Guid UserId,
    string Email,
    string Role,
    DateTime CriadoEm);

public sealed record ListarUsuariosOutcome(ProxyResult? Error, UsuarioListDto? Page);
