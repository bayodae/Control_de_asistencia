using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sicad.Api.Contracts;

public sealed class AulaQuery : PaginationQuery
{
    public string? Tipo { get; init; }
}

public sealed record GuardarAulaRequest(
    [Required, StringLength(20)] string Codigo,
    [Required, StringLength(60)] string Tipo,
    [Range(1, 1000)] int Capacidad,
    [property: JsonRequired] bool Activo);

public sealed record AulaResponse(
    Guid Id,
    string Codigo,
    string Tipo,
    int Capacidad,
    bool Activo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
