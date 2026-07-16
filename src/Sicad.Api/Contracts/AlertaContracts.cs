using System.ComponentModel.DataAnnotations;

namespace Sicad.Api.Contracts;

public sealed record CrearAlertaRequest(
    Guid? UsuarioId,
    [Required, StringLength(50)] string Tipo,
    [Required, RegularExpression("^(Informativa|Advertencia|Critica|Crítica)$")] string Nivel,
    [Required, StringLength(1000)] string Mensaje);

public sealed record AlertaResponse(
    Guid Id,
    Guid? UsuarioId,
    string? Usuario,
    string Tipo,
    string Nivel,
    string Mensaje,
    bool Leida,
    DateTimeOffset? LeidaAt,
    DateTimeOffset CreatedAt);

public sealed class AlertaQuery : PaginationQuery
{
    public bool? Leida { get; init; }
    public string? Nivel { get; init; }
    public string? Tipo { get; init; }
}

public sealed record LecturaAlertaRequest(bool Leida = true);
