using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sicad.Api.Contracts;

public sealed class CursoQuery : PaginationQuery
{
    public int? Semestre { get; init; }
}

public sealed record GuardarCursoRequest(
    [Required, StringLength(20)] string Codigo,
    [Required, StringLength(160)] string Nombre,
    [Range(1, 20)] int Semestre,
    [Range(1, 10)] int Creditos,
    [Range(1, 20)] int Horas,
    [property: JsonRequired] bool Activo);

public sealed record CursoResponse(
    Guid Id,
    string Codigo,
    string Nombre,
    int Semestre,
    int Creditos,
    int Horas,
    bool Activo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
