using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/cursos")]
public sealed class CursosController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<CursoResponse>>> GetAll(
        [FromQuery] CursoQuery request, CancellationToken cancellationToken)
    {
        var query = db.Cursos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => x.Codigo.ToLower().Contains(search) || x.Nombre.ToLower().Contains(search));
        }
        if (request.Activo.HasValue) query = query.Where(x => x.Activo == request.Activo.Value);
        if (request.Semestre.HasValue) query = query.Where(x => x.Semestre == request.Semestre.Value);
        var projected = query.OrderBy(x => x.Codigo).Select(x => new CursoResponse(
            x.Id, x.Codigo, x.Nombre, x.Semestre, x.Creditos, x.Horas, x.Activo, x.CreatedAt, x.UpdatedAt));
        return Ok(await projected.ToPagedAsync(request.Page, request.PageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CursoResponse>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await db.Cursos.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? NotFound() : Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPost]
    public async Task<ActionResult<CursoResponse>> Create(GuardarCursoRequest request, CancellationToken ct)
    {
        var entity = new Curso();
        Apply(entity, request);
        if (await db.Cursos.AnyAsync(x => x.Codigo == entity.Codigo, ct)) return Conflict("El código ya está registrado.");
        db.Cursos.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CursoResponse>> Update(Guid id, GuardarCursoRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Cursos.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        Apply(entity, request);
        if (await db.Cursos.AnyAsync(x => x.Id != id && x.Codigo == entity.Codigo, ct)) return Conflict("El código ya está registrado.");
        if (!entity.Activo && (await HasActiveSchedules(id, ct) || await HasActiveGroups(id, ct)))
            return Conflict("No se puede desactivar un curso con horarios o grupos activos.");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPatch("{id:guid}/estado")]
    public async Task<ActionResult<CursoResponse>> ChangeState(Guid id, EstadoRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Cursos.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (!request.Activo && (await HasActiveSchedules(id, ct) || await HasActiveGroups(id, ct)))
            return Conflict("No se puede desactivar un curso con horarios o grupos activos.");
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
        var entity = await db.Cursos.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (await HasActiveSchedules(id, ct)) return Conflict("No se puede eliminar un curso con horarios activos.");
        if (await db.Grupos.AnyAsync(x => x.CursoId == id, ct))
            return Conflict("No se puede eliminar un curso que conserva grupos académicos.");
        entity.Activo = false;
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    private static void Apply(Curso entity, GuardarCursoRequest request)
    {
        entity.Codigo = request.Codigo.Trim().ToUpperInvariant();
        entity.Nombre = request.Nombre.Trim();
        entity.Semestre = request.Semestre;
        entity.Creditos = request.Creditos;
        entity.Horas = request.Horas;
        entity.Activo = request.Activo;
    }

    private Task<bool> HasActiveSchedules(Guid id, CancellationToken ct) =>
        db.Horarios.AnyAsync(x => x.Grupo.CursoId == id && x.Activo, ct);

    private Task<bool> HasActiveGroups(Guid id, CancellationToken ct) =>
        db.Grupos.AnyAsync(x => x.CursoId == id && x.Activo, ct);

    private ObjectResult Conflict(string detail) => Problem(statusCode: 409, title: "Conflicto", detail: detail);
}
