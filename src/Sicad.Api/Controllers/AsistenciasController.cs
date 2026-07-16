using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;
using Sicad.Api.Services;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/asistencias")]
[Authorize(Policy = PolicyNames.RegistroAsistencia)]
public sealed class AsistenciasController(
    ApplicationDbContext db,
    TimeProvider timeProvider,
    TimeZoneInfo applicationTimeZone) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AsistenciaResponse>>> GetAll(
        [FromQuery] AsistenciaQuery request,
        CancellationToken cancellationToken)
    {
        var query = Asistencias();
        var docenteId = await CurrentTeacherIdIfRequired(cancellationToken);
        if (docenteId.HasValue) query = query.Where(x => x.Horario.DocenteId == docenteId.Value);
        if (request.HorarioId.HasValue) query = query.Where(x => x.HorarioId == request.HorarioId.Value);
        if (request.DocenteId.HasValue) query = query.Where(x => x.Horario.DocenteId == request.DocenteId.Value);
        if (request.Desde.HasValue) query = query.Where(x => x.Fecha >= request.Desde.Value);
        if (request.Hasta.HasValue) query = query.Where(x => x.Fecha <= request.Hasta.Value);
        if (!string.IsNullOrWhiteSpace(request.Estado)) query = query.Where(x => x.Estado == request.Estado.Trim());
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => (x.Horario.Docente.Nombres + " " + x.Horario.Docente.Apellidos)
                    .ToLower().Contains(search)
                || x.Horario.Grupo.Curso.Nombre.ToLower().Contains(search)
                || (x.RegistradoPor.UserName ?? string.Empty).ToLower().Contains(search));
        }

        query = query.OrderByDescending(x => x.Fecha).ThenByDescending(x => x.HoraEntrada);
        return Ok(await Project(query)
            .ToPagedAsync(request.Page, request.PageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AsistenciaResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = Asistencias().Where(x => x.Id == id);
        var response = await Project(query).SingleOrDefaultAsync(cancellationToken);
        if (response is null) return NotFound();
        if (!await CanReadSchedule(response.HorarioId, cancellationToken)) return Forbid();
        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<AsistenciaResponse>> Create(
        GuardarAsistenciaRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var validation = await ValidateAsync(request, null, cancellationToken);
        if (validation is not null) return validation;
        if (!await CanManageSchedule(request.HorarioId, cancellationToken)) return Forbid();

        var entity = new Asistencia
        {
            RegistradoPorId = User.GetUserId()
        };
        Apply(entity, request);
        db.Asistencias.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        var response = await Project(Asistencias().Where(x => x.Id == entity.Id))
            .SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AsistenciaResponse>> Update(
        Guid id,
        GuardarAsistenciaRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Asistencias.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        if (!await CanManageSchedule(entity.HorarioId, cancellationToken)
            || !await CanManageSchedule(request.HorarioId, cancellationToken)) return Forbid();
        var validation = await ValidateAsync(request, id, cancellationToken);
        if (validation is not null) return validation;
        Apply(entity, request);
        await db.SaveChangesAsync(cancellationToken);
        var response = await Project(Asistencias().Where(x => x.Id == id))
            .SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Asistencias.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        if (!await CanManageSchedule(entity.HorarioId, cancellationToken)) return Forbid();
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<Asistencia> Asistencias() => db.Asistencias
        .IgnoreQueryFilters().AsNoTracking().Where(x => x.DeletedAt == null);

    private static IQueryable<AsistenciaResponse> Project(IQueryable<Asistencia> query) =>
        query.Select(x => new AsistenciaResponse(
            x.Id, x.HorarioId, x.Fecha, x.HoraEntrada, x.HoraSalida, x.Origen, x.Estado, x.Observacion,
            x.RegistradoPorId, x.RegistradoPor.UserName ?? string.Empty,
            x.Horario.DocenteId, x.Horario.Docente.Nombres + " " + x.Horario.Docente.Apellidos,
            x.Horario.Grupo.CursoId, x.Horario.Grupo.Curso.Nombre, x.CreatedAt, x.UpdatedAt));

    private async Task<ActionResult?> ValidateAsync(
        GuardarAsistenciaRequest request,
        Guid? excludingId,
        CancellationToken cancellationToken)
    {
        var timeError = AsistenciaRules.ValidateTimes(request.HoraEntrada, request.HoraSalida);
        if (timeError.HasValue) return Validation(timeError.Value.Key, timeError.Value.Message);
        if (!string.Equals(request.Origen, "Manual", StringComparison.Ordinal))
            return Validation("origen", "Este endpoint solo admite registros de origen Manual.");
        if (request.Fecha == default) return Validation("fecha", "fecha es obligatoria.");
        var localNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), applicationTimeZone);
        if (request.Fecha > DateOnly.FromDateTime(localNow.DateTime))
            return Validation("fecha", "No se permiten asistencias con fecha futura.");

        var schedule = await db.Horarios.AsNoTracking()
            .Where(x => x.Id == request.HorarioId && x.Activo)
            .Select(x => new { x.Dia })
            .SingleOrDefaultAsync(cancellationToken);
        if (schedule is null) return Validation("horarioId", "La sección no existe o no está activa.");

        if (!AsistenciaRules.DateMatchesSchedule(request.Fecha, schedule.Dia))
            return Validation("fecha", "La fecha no corresponde al día configurado para la sección.");

        if (await db.Asistencias.AnyAsync(
                x => x.Id != excludingId && x.HorarioId == request.HorarioId && x.Fecha == request.Fecha,
                cancellationToken))
            return Problem(statusCode: 409, title: "Conflicto",
                detail: "Ya existe una asistencia para la sección en esa fecha.");
        return null;
    }

    private async Task<bool> CanManageSchedule(Guid scheduleId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole(RoleNames.Docente)) return true;
        var docenteId = await CurrentTeacherIdIfRequired(cancellationToken);
        return docenteId.HasValue && await db.Horarios
            .AnyAsync(x => x.Id == scheduleId && x.DocenteId == docenteId.Value, cancellationToken);
    }

    private async Task<bool> CanReadSchedule(Guid scheduleId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole(RoleNames.Docente)) return true;
        var docenteId = await CurrentTeacherIdIfRequired(cancellationToken);
        return docenteId.HasValue && await db.Horarios.IgnoreQueryFilters()
            .AnyAsync(x => x.Id == scheduleId && x.DocenteId == docenteId.Value, cancellationToken);
    }

    private async Task<Guid?> CurrentTeacherIdIfRequired(CancellationToken cancellationToken)
    {
        if (!User.IsInRole(RoleNames.Docente)) return null;
        var userId = User.GetUserId();
        var docenteId = await db.Users.Where(x => x.Id == userId).Select(x => x.DocenteId)
            .SingleOrDefaultAsync(cancellationToken);
        if (!docenteId.HasValue) throw new ForbiddenException("El usuario Docente no está vinculado a un perfil docente.");
        return docenteId;
    }

    private static void Apply(Asistencia entity, GuardarAsistenciaRequest request)
    {
        entity.HorarioId = request.HorarioId;
        entity.Fecha = request.Fecha;
        entity.HoraEntrada = request.HoraEntrada;
        entity.HoraSalida = request.HoraSalida;
        entity.Origen = "Manual";
        entity.Estado = request.Estado.Trim();
        entity.Observacion = string.IsNullOrWhiteSpace(request.Observacion) ? null : request.Observacion.Trim();
    }

    private ActionResult Validation(string key, string message) => ValidationProblem(
        new ValidationProblemDetails(new Dictionary<string, string[]> { [key] = [message] }));
}
