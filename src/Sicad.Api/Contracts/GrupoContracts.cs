using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sicad.Api.Contracts;

public sealed record GuardarGrupoRequest(
    Guid CursoId,
    [Required, StringLength(30)] string Nombre,
    [property: JsonRequired] bool Activo);

public sealed record GrupoResponse(
    Guid Id,
    Guid CursoId,
    string CursoCodigo,
    string Curso,
    string Nombre,
    bool Activo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
