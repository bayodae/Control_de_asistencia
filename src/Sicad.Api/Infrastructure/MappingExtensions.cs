using Sicad.Api.Contracts;
using Sicad.Api.Domain;

namespace Sicad.Api.Infrastructure;

public static class MappingExtensions
{
    public static DocenteResponse ToResponse(this Docente x) => new(
        x.Id, x.Dni, x.Codigo, x.Nombres, x.Apellidos, $"{x.Nombres} {x.Apellidos}", x.Correo,
        x.Telefono, x.Categoria, x.Especialidad, x.Activo, x.CreatedAt, x.UpdatedAt);

    public static CursoResponse ToResponse(this Curso x) => new(
        x.Id, x.Codigo, x.Nombre, x.Semestre, x.Creditos, x.Horas, x.Activo, x.CreatedAt, x.UpdatedAt);

    public static AulaResponse ToResponse(this Aula x) => new(
        x.Id, x.Codigo, x.Tipo, x.Capacidad, x.Activo, x.CreatedAt, x.UpdatedAt);

    public static GrupoResponse ToResponse(this Grupo x) => new(
        x.Id, x.CursoId, x.Curso.Codigo, x.Curso.Nombre, x.Nombre, x.Activo, x.CreatedAt, x.UpdatedAt);

    public static HorarioResponse ToResponse(this Horario x) => new(
        x.Id, x.GrupoId, x.Grupo.Nombre, x.Grupo.CursoId, x.Grupo.Curso.Codigo, x.Grupo.Curso.Nombre,
        x.DocenteId, $"{x.Docente.Nombres} {x.Docente.Apellidos}", x.AulaId, x.Aula.Codigo, x.Tipo,
        x.Dia, x.HoraInicio, x.HoraFin, x.Activo, x.CreatedAt, x.UpdatedAt);

    public static AsistenciaResponse ToResponse(this Asistencia x) => new(
        x.Id, x.HorarioId, x.Fecha, x.HoraEntrada, x.HoraSalida, x.Origen,
        x.Estado, x.Observacion, x.RegistradoPorId,
        x.RegistradoPor.UserName ?? string.Empty, x.Horario.DocenteId,
        $"{x.Horario.Docente.Nombres} {x.Horario.Docente.Apellidos}",
        x.Horario.Grupo.CursoId, x.Horario.Grupo.Curso.Nombre, x.CreatedAt, x.UpdatedAt);

    public static AlertaResponse ToResponse(this Alerta x) => new(
        x.Id, x.UsuarioId, x.Usuario?.UserName, x.Tipo, x.Nivel, x.Mensaje,
        x.Leida, x.LeidaAt, x.CreatedAt);
}
