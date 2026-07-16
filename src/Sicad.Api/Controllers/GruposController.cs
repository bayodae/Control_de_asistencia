using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/grupos")]
public sealed class GruposController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<GrupoResponse>>> GetAll(
        [FromQuery] PaginationQuery request, [FromQuery] Guid? cursoId, CancellationToken ct)
    {
        var query = db.Grupos.AsNoTracking().Include(x => x.Curso).AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => x.Nombre.ToLower().Contains(search)
                || x.Curso.Codigo.ToLower().Contains(search)
                || x.Curso.Nombre.ToLower().Contains(search));
        }
        if (request.Activo.HasValue) query = query.Where(x => x.Activo == request.Activo.Value);
        if (cursoId.HasValue) query = query.Where(x => x.CursoId == cursoId.Value);
        var projected = query.OrderBy(x => x.Curso.Codigo).ThenBy(x => x.Nombre)
            .Select(x => new GrupoResponse(x.Id, x.CursoId, x.Curso.Codigo, x.Curso.Nombre,
                x.Nombre, x.Activo, x.CreatedAt, x.UpdatedAt));
        return Ok(await projected.ToPagedAsync(request.Page, request.PageSize, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GrupoResponse>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await db.Grupos.AsNoTracking().Include(x => x.Curso).SingleOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? NotFound() : Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPost]
    public async Task<ActionResult<GrupoResponse>> Create(GuardarGrupoRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        if (!await db.Cursos.AnyAsync(x => x.Id == request.CursoId && x.Activo, ct))
            return ValidationCurso();
        var entity = new Grupo { CursoId = request.CursoId, Nombre = request.Nombre.Trim().ToUpperInvariant(), Activo = request.Activo };
        if (await IsDuplicate(entity, null, ct)) return Conflict("Ya existe ese grupo para el curso.");
        db.Grupos.Add(entity);
        await db.SaveChangesAsync(ct);
        await db.Entry(entity).Reference(x => x.Curso).LoadAsync(ct);
        var response = entity.ToResponse();
        await transaction.CommitAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<GrupoResponse>> Update(Guid id, GuardarGrupoRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Grupos.Include(x => x.Curso).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (!await db.Cursos.AnyAsync(x => x.Id == request.CursoId && x.Activo, ct)) return ValidationCurso();
        if (entity.CursoId != request.CursoId
            && await db.Horarios.IgnoreQueryFilters().AnyAsync(x => x.GrupoId == id, ct))
            return Conflict("No se puede cambiar el curso de un grupo que tiene horarios históricos.");
        entity.CursoId = request.CursoId;
        entity.Nombre = request.Nombre.Trim().ToUpperInvariant();
        entity.Activo = request.Activo;
        if (await IsDuplicate(entity, id, ct)) return Conflict("Ya existe ese grupo para el curso.");
        if (!entity.Activo && await HasActiveSchedules(id, ct)) return Conflict("No se puede desactivar un grupo con horarios activos.");
        await db.SaveChangesAsync(ct);
        entity.Curso = await db.Cursos.SingleAsync(x => x.Id == entity.CursoId, ct);
        var response = entity.ToResponse();
        await transaction.CommitAsync(ct);
        return Ok(response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPatch("{id:guid}/estado")]
    public async Task<ActionResult<GrupoResponse>> ChangeState(Guid id, EstadoRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Grupos.Include(x => x.Curso).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (!request.Activo && await HasActiveSchedules(id, ct)) return Conflict("No se puede desactivar un grupo con horarios activos.");
        if (request.Activo && !entity.Curso.Activo)
            return Conflict("No se puede activar un grupo cuyo curso está inactivo.");
        entity.Activo = request.Activo;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Grupos.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (await HasActiveSchedules(id, ct)) return Conflict("No se puede eliminar un grupo con horarios activos.");
        entity.Activo = false;
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    private Task<bool> IsDuplicate(Grupo x, Guid? excluding, CancellationToken ct) =>
        db.Grupos.AnyAsync(g => g.Id != excluding && g.CursoId == x.CursoId && g.Nombre == x.Nombre, ct);
    private Task<bool> HasActiveSchedules(Guid id, CancellationToken ct) =>
        db.Horarios.AnyAsync(x => x.GrupoId == id && x.Activo, ct);
    private ObjectResult Conflict(string detail) => Problem(statusCode: 409, title: "Conflicto", detail: detail);
    private ActionResult ValidationCurso() => ValidationProblem(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["cursoId"] = ["El curso no existe o no está activo."] }));
}
