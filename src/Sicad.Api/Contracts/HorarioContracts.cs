using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sicad.Api.Domain;

namespace Sicad.Api.Contracts;

public sealed record GuardarHorarioRequest(
    Guid GrupoId,
    Guid DocenteId,
    Guid AulaId,
    [Required, RegularExpression("^(Teoria|Teoría|Practica|Práctica|Laboratorio)$")]
    string Tipo,
    DiaSemana Dia,
    TimeOnly HoraInicio,
    TimeOnly HoraFin,
    [property: JsonRequired] bool Activo);

public sealed record HorarioResponse(
    Guid Id,
    Guid GrupoId,
    string Grupo,
    Guid CursoId,
    string CursoCodigo,
    string Curso,
    Guid DocenteId,
    string Docente,
    Guid AulaId,
    string Aula,
    string Tipo,
    DiaSemana Dia,
    TimeOnly HoraInicio,
    TimeOnly HoraFin,
    bool Activo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed class HorarioQuery : PaginationQuery
{
    public Guid? CursoId { get; init; }
    public Guid? DocenteId { get; init; }
    public Guid? AulaId { get; init; }
    public DiaSemana? Dia { get; init; }
    public string? Tipo { get; init; }
}
