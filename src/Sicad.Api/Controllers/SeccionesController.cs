using System.Data;
using System.Globalization;
using System.Text;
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
[Route("api/secciones")]
public sealed class SeccionesController(
    ApplicationDbContext db,
    IHorarioConflictService conflictService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<HorarioResponse>>> GetAll(
        [FromQuery] HorarioQuery request,
        CancellationToken cancellationToken)
    {
        var query = ApplyFilters(Horarios(), request);
        query = await RestrictForTeacherAsync(query, cancellationToken);
        query = query
            .OrderBy(x => x.Dia).ThenBy(x => x.HoraInicio).ThenBy(x => x.Grupo.Curso.Codigo);
        return Ok(await Project(query)
            .ToPagedAsync(request.Page, request.PageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<HorarioResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = await RestrictForTeacherAsync(Horarios(), cancellationToken);
        query = query.Where(x => x.Id == id);
        var response = await Project(query).SingleOrDefaultAsync(cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPost]
    public async Task<ActionResult<HorarioResponse>> Create(
        GuardarHorarioRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        await conflictService.ValidateAsync(request, null, cancellationToken);

        var entity = new Horario();
        Apply(entity, request);
        db.Horarios.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        var response = await Project(Horarios().Where(x => x.Id == entity.Id))
            .SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<HorarioResponse>> Update(
        Guid id,
        GuardarHorarioRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Horarios.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();

        if (await db.Asistencias.IgnoreQueryFilters()
            .AnyAsync(x => x.HorarioId == id, cancellationToken))
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflicto",
                detail: "La sección tiene asistencias registradas; sus datos estructurales ya no pueden modificarse. Use el cambio de estado.");
        }

        await conflictService.ValidateAsync(request, id, cancellationToken);
        Apply(entity, request);
        await db.SaveChangesAsync(cancellationToken);
        var response = await Project(Horarios().Where(x => x.Id == id))
            .SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPatch("{id:guid}/estado")]
    public async Task<ActionResult<HorarioResponse>> ChangeState(
        Guid id,
        EstadoRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Horarios.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();

        if (request.Activo)
        {
            await conflictService.ValidateAsync(new GuardarHorarioRequest(
                entity.GrupoId, entity.DocenteId, entity.AulaId, entity.Tipo,
                entity.Dia, entity.HoraInicio, entity.HoraFin, true), id, cancellationToken);
        }

        entity.Activo = request.Activo;
        await db.SaveChangesAsync(cancellationToken);
        var response = await Project(Horarios().Where(x => x.Id == id))
            .SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Horarios.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        entity.Activo = false;
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("export")]
    [Produces("text/csv")]
    public async Task<IActionResult> Export(
        [FromQuery] HorarioQuery request,
        CancellationToken cancellationToken)
    {
        var query = ApplyFilters(Horarios(), request);
        query = await RestrictForTeacherAsync(query, cancellationToken);
        query = query
            .OrderBy(x => x.Dia).ThenBy(x => x.HoraInicio)
            .Take(10001);
        var rows = await Project(query).ToListAsync(cancellationToken);

        if (rows.Count > 10000)
        {
            return Problem(statusCode: StatusCodes.Status413PayloadTooLarge,
                title: "Exportación demasiado grande",
                detail: "La exportación admite hasta 10000 filas; aplique filtros más específicos.");
        }

        var csv = new StringBuilder();
        csv.AppendLine("CursoCodigo,Curso,Grupo,Docente,Aula,Tipo,Dia,HoraInicio,HoraFin,Activo");
        foreach (var row in rows)
        {
            csv.Append(Csv(row.CursoCodigo)).Append(',')
                .Append(Csv(row.Curso)).Append(',')
                .Append(Csv(row.Grupo)).Append(',')
                .Append(Csv(row.Docente)).Append(',')
                .Append(Csv(row.Aula)).Append(',')
                .Append(Csv(row.Tipo)).Append(',')
                .Append(row.Dia).Append(',')
                .Append(row.HoraInicio.ToString("HH:mm", CultureInfo.InvariantCulture)).Append(',')
                .Append(row.HoraFin.ToString("HH:mm", CultureInfo.InvariantCulture)).Append(',')
                .AppendLine(row.Activo ? "Sí" : "No");
        }

        return File(new UTF8Encoding(true).GetBytes(csv.ToString()), "text/csv; charset=utf-8",
            $"horarios-{DateTime.UtcNow:yyyyMMdd-HHmm}.csv");
    }

    private IQueryable<Horario> Horarios() => db.Horarios.IgnoreQueryFilters()
        .AsNoTracking().Where(x => x.DeletedAt == null);

    private static IQueryable<HorarioResponse> Project(IQueryable<Horario> query) =>
        query.Select(x => new HorarioResponse(
            x.Id, x.GrupoId, x.Grupo.Nombre, x.Grupo.CursoId, x.Grupo.Curso.Codigo, x.Grupo.Curso.Nombre,
            x.DocenteId, x.Docente.Nombres + " " + x.Docente.Apellidos, x.AulaId, x.Aula.Codigo, x.Tipo,
            x.Dia, x.HoraInicio, x.HoraFin, x.Activo, x.CreatedAt, x.UpdatedAt));

    private static IQueryable<Horario> ApplyFilters(
        IQueryable<Horario> query,
        HorarioQuery request)
    {
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => x.Grupo.Curso.Codigo.ToLower().Contains(search)
                || x.Grupo.Curso.Nombre.ToLower().Contains(search)
                || x.Grupo.Nombre.ToLower().Contains(search)
                || (x.Docente.Nombres + " " + x.Docente.Apellidos).ToLower().Contains(search)
                || x.Aula.Codigo.ToLower().Contains(search));
        }
        if (request.Activo.HasValue) query = query.Where(x => x.Activo == request.Activo.Value);
        if (request.CursoId.HasValue) query = query.Where(x => x.Grupo.CursoId == request.CursoId.Value);
        if (request.DocenteId.HasValue) query = query.Where(x => x.DocenteId == request.DocenteId.Value);
        if (request.AulaId.HasValue) query = query.Where(x => x.AulaId == request.AulaId.Value);
        if (request.Dia.HasValue) query = query.Where(x => x.Dia == request.Dia.Value);
        if (!string.IsNullOrWhiteSpace(request.Tipo))
        {
            var tipo = NormalizeType(request.Tipo);
            query = query.Where(x => x.Tipo == tipo);
        }
        return query;
    }

    private static void Apply(Horario entity, GuardarHorarioRequest request)
    {
        entity.GrupoId = request.GrupoId;
        entity.DocenteId = request.DocenteId;
        entity.AulaId = request.AulaId;
        entity.Tipo = NormalizeType(request.Tipo);
        entity.Dia = request.Dia;
        entity.HoraInicio = request.HoraInicio;
        entity.HoraFin = request.HoraFin;
        entity.Activo = request.Activo;
    }

    private async Task<IQueryable<Horario>> RestrictForTeacherAsync(
        IQueryable<Horario> query,
        CancellationToken cancellationToken)
    {
        if (!User.IsInRole(RoleNames.Docente)) return query;
        var userId = User.GetUserId();
        var docenteId = await db.Users.Where(x => x.Id == userId)
            .Select(x => x.DocenteId).SingleOrDefaultAsync(cancellationToken);
        if (!docenteId.HasValue)
            throw new ForbiddenException("El usuario Docente no está vinculado a un perfil docente.");
        return query.Where(x => x.DocenteId == docenteId.Value);
    }

    private static string Csv(string value)
    {
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    public static string NormalizeType(string value) => value.Trim() switch
    {
        "Teoría" => "Teoria",
        "Práctica" => "Practica",
        var canonical => canonical
    };
}
