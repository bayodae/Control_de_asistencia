using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/aulas")]
public sealed class AulasController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AulaResponse>>> GetAll(
        [FromQuery] AulaQuery request, CancellationToken ct)
    {
        var query = db.Aulas.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => x.Codigo.ToLower().Contains(search) || x.Tipo.ToLower().Contains(search));
        }
        if (request.Activo.HasValue) query = query.Where(x => x.Activo == request.Activo.Value);
        if (!string.IsNullOrWhiteSpace(request.Tipo)) query = query.Where(x => x.Tipo == request.Tipo.Trim());
        var projected = query.OrderBy(x => x.Codigo).Select(x => new AulaResponse(
            x.Id, x.Codigo, x.Tipo, x.Capacidad, x.Activo, x.CreatedAt, x.UpdatedAt));
        return Ok(await projected.ToPagedAsync(request.Page, request.PageSize, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AulaResponse>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await db.Aulas.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return entity is null ? NotFound() : Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPost]
    public async Task<ActionResult<AulaResponse>> Create(GuardarAulaRequest request, CancellationToken ct)
    {
        var entity = new Aula();
        Apply(entity, request);
        if (await db.Aulas.AnyAsync(x => x.Codigo == entity.Codigo, ct)) return Conflict("El código ya está registrado.");
        db.Aulas.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AulaResponse>> Update(Guid id, GuardarAulaRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Aulas.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        Apply(entity, request);
        if (await db.Aulas.AnyAsync(x => x.Id != id && x.Codigo == entity.Codigo, ct)) return Conflict("El código ya está registrado.");
        if (!entity.Activo && await HasActiveSchedules(id, ct)) return Conflict("No se puede desactivar un aula con horarios activos.");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPatch("{id:guid}/estado")]
    public async Task<ActionResult<AulaResponse>> ChangeState(Guid id, EstadoRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, ct);
        var entity = await db.Aulas.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (!request.Activo && await HasActiveSchedules(id, ct)) return Conflict("No se puede desactivar un aula con horarios activos.");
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
        var entity = await db.Aulas.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return NotFound();
        if (await HasActiveSchedules(id, ct)) return Conflict("No se puede eliminar un aula con horarios activos.");
        entity.Activo = false;
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    private static void Apply(Aula entity, GuardarAulaRequest request)
    {
        entity.Codigo = request.Codigo.Trim().ToUpperInvariant();
        entity.Tipo = request.Tipo.Trim();
        entity.Capacidad = request.Capacidad;
        entity.Activo = request.Activo;
    }

    private Task<bool> HasActiveSchedules(Guid id, CancellationToken ct) =>
        db.Horarios.AnyAsync(x => x.AulaId == id && x.Activo, ct);

    private ObjectResult Conflict(string detail) => Problem(statusCode: 409, title: "Conflicto", detail: detail);
}
