using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/docentes")]
public sealed class DocentesController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PolicyNames.GestionAcademica)]
    public async Task<ActionResult<PagedResult<DocenteResponse>>> GetAll(
        [FromQuery] DocenteQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Docentes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => x.Dni.Contains(search)
                || x.Codigo.ToLower().Contains(search)
                || x.Nombres.ToLower().Contains(search)
                || x.Apellidos.ToLower().Contains(search)
                || x.Correo.ToLower().Contains(search));
        }

        if (request.Activo.HasValue) query = query.Where(x => x.Activo == request.Activo.Value);
        if (!string.IsNullOrWhiteSpace(request.Categoria))
            query = query.Where(x => x.Categoria == request.Categoria.Trim());
        var projected = query.OrderBy(x => x.Apellidos).ThenBy(x => x.Nombres)
            .Select(x => new DocenteResponse(
                x.Id, x.Dni, x.Codigo, x.Nombres, x.Apellidos, x.Nombres + " " + x.Apellidos,
                x.Correo, x.Telefono, x.Categoria, x.Especialidad, x.Activo, x.CreatedAt, x.UpdatedAt));
        return Ok(await projected.ToPagedAsync(request.Page, request.PageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PolicyNames.GestionAcademica)]
    public async Task<ActionResult<DocenteResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var entity = await db.Docentes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entity is null ? NotFound() : Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPost]
    public async Task<ActionResult<DocenteResponse>> Create(
        GuardarDocenteRequest request,
        CancellationToken cancellationToken)
    {
        var entity = new Docente();
        Apply(entity, request);
        var duplicate = await FindDuplicateAsync(entity, null, cancellationToken);
        if (duplicate is not null) return Conflict(duplicate);
        db.Docentes.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DocenteResponse>> Update(
        Guid id,
        GuardarDocenteRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Docentes.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        Apply(entity, request);
        var duplicate = await FindDuplicateAsync(entity, id, cancellationToken);
        if (duplicate is not null) return Conflict(duplicate);
        if (!entity.Activo && (await HasActiveAssignmentsAsync(id, cancellationToken)
            || await HasActiveUserAsync(id, cancellationToken)))
            return Conflict("No se puede desactivar un docente con horarios o usuarios activos.");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPatch("{id:guid}/estado")]
    public async Task<ActionResult<DocenteResponse>> ChangeState(
        Guid id,
        EstadoRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Docentes.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        if (!request.Activo && (await HasActiveAssignmentsAsync(id, cancellationToken)
            || await HasActiveUserAsync(id, cancellationToken)))
            return Conflict("No se puede desactivar un docente con horarios o usuarios activos.");
        entity.Activo = request.Activo;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var entity = await db.Docentes.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        if (await HasActiveAssignmentsAsync(id, cancellationToken)
            || await db.Users.AnyAsync(x => x.DocenteId == id && x.Activo, cancellationToken))
            return Conflict("No se puede eliminar un docente con horarios o usuarios activos.");
        entity.Activo = false;
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private static void Apply(Docente entity, GuardarDocenteRequest request)
    {
        entity.Dni = request.Dni.Trim();
        entity.Codigo = request.Codigo.Trim().ToUpperInvariant();
        entity.Nombres = request.Nombres.Trim();
        entity.Apellidos = request.Apellidos.Trim();
        entity.Correo = request.Correo.Trim().ToLowerInvariant();
        entity.Telefono = string.IsNullOrWhiteSpace(request.Telefono) ? null : request.Telefono.Trim();
        entity.Categoria = request.Categoria.Trim();
        entity.Especialidad = string.IsNullOrWhiteSpace(request.Especialidad) ? null : request.Especialidad.Trim();
        entity.Activo = request.Activo;
    }

    private async Task<string?> FindDuplicateAsync(Docente entity, Guid? excludingId, CancellationToken ct)
    {
        if (await db.Docentes.AnyAsync(x => x.Id != excludingId && x.Dni == entity.Dni, ct)) return "El DNI ya está registrado.";
        if (await db.Docentes.AnyAsync(x => x.Id != excludingId && x.Codigo == entity.Codigo, ct)) return "El código ya está registrado.";
        if (await db.Docentes.AnyAsync(x => x.Id != excludingId && x.Correo == entity.Correo, ct)) return "El correo ya está registrado.";
        return null;
    }

    private Task<bool> HasActiveAssignmentsAsync(Guid id, CancellationToken ct) =>
        db.Horarios.AnyAsync(x => x.DocenteId == id && x.Activo, ct);

    private Task<bool> HasActiveUserAsync(Guid id, CancellationToken ct) =>
        db.Users.AnyAsync(x => x.DocenteId == id && x.Activo, ct);

    private ObjectResult Conflict(string detail) => Problem(
        statusCode: StatusCodes.Status409Conflict, title: "Conflicto", detail: detail);
}
