using System.ComponentModel.DataAnnotations;

namespace Sicad.Api.Contracts;

public sealed record GuardarAsistenciaRequest(
    Guid HorarioId,
    DateOnly Fecha,
    TimeOnly? HoraEntrada,
    TimeOnly? HoraSalida,
    [Required, RegularExpression("^(Manual|Dispositivo|Importacion)$")] string Origen,
    [Required, RegularExpression("^(Presente|Ausente|Tardanza|Justificado)$")] string Estado,
    [StringLength(500)] string? Observacion);

public sealed record AsistenciaResponse(
    Guid Id,
    Guid HorarioId,
    DateOnly Fecha,
    TimeOnly? HoraEntrada,
    TimeOnly? HoraSalida,
    string Origen,
    string Estado,
    string? Observacion,
    Guid RegistradoPorId,
    string RegistradoPor,
    Guid DocenteId,
    string Docente,
    Guid CursoId,
    string Curso,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed class AsistenciaQuery : PaginationQuery
{
    public Guid? HorarioId { get; init; }
    public Guid? DocenteId { get; init; }
    public DateOnly? Desde { get; init; }
    public DateOnly? Hasta { get; init; }
    public string? Estado { get; init; }
}
