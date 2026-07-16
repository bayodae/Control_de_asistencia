using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/alertas")]
public sealed class AlertasController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AlertaResponse>>> GetAll(
        [FromQuery] AlertaQuery request,
        CancellationToken cancellationToken)
    {
        var query = Alerts().AsNoTracking();
        if (User.IsInRole(RoleNames.Docente))
        {
            var userId = User.GetUserId();
            query = query.Where(x => x.UsuarioId == userId);
        }
        if (request.Leida.HasValue) query = query.Where(x => x.Leida == request.Leida.Value);
        if (!string.IsNullOrWhiteSpace(request.Nivel))
        {
            var nivel = NormalizeLevel(request.Nivel);
            query = query.Where(x => x.Nivel == nivel);
        }
        if (!string.IsNullOrWhiteSpace(request.Tipo)) query = query.Where(x => x.Tipo == request.Tipo.Trim());
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => x.Tipo.ToLower().Contains(search)
                || x.Mensaje.ToLower().Contains(search)
                || (x.Usuario != null && x.Usuario.UserName != null
                    && x.Usuario.UserName.ToLower().Contains(search)));
        }
        var orderedQuery = query.OrderByDescending(x => x.CreatedAt);
        return Ok(await Project(orderedQuery)
            .ToPagedAsync(request.Page, request.PageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AlertaResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var query = Alerts().AsNoTracking().Where(x => x.Id == id);
        var response = await Project(query).SingleOrDefaultAsync(cancellationToken);
        if (response is null) return NotFound();
        if (!CanRead(response)) return Forbid();
        return Ok(response);
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPost]
    public async Task<ActionResult<AlertaResponse>> Create(
        CrearAlertaRequest request,
        CancellationToken cancellationToken)
    {
        if (request.UsuarioId.HasValue
            && !await db.Users.AnyAsync(x => x.Id == request.UsuarioId.Value && x.Activo, cancellationToken))
            return ValidationUser();
        var entity = new Alerta();
        Apply(entity, request);
        db.Alertas.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        var responseQuery = Alerts().AsNoTracking().Where(x => x.Id == entity.Id);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id },
            await Project(responseQuery).SingleAsync(cancellationToken));
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AlertaResponse>> Update(
        Guid id,
        CrearAlertaRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await db.Alertas.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        if (request.UsuarioId.HasValue
            && !await db.Users.AnyAsync(x => x.Id == request.UsuarioId.Value && x.Activo, cancellationToken))
            return ValidationUser();
        Apply(entity, request);
        entity.Leida = false;
        entity.LeidaAt = null;
        await db.SaveChangesAsync(cancellationToken);
        var responseQuery = Alerts().AsNoTracking().Where(x => x.Id == id);
        return Ok(await Project(responseQuery).SingleAsync(cancellationToken));
    }

    [HttpPatch("{id:guid}/leida")]
    public async Task<ActionResult<AlertaResponse>> ChangeReadState(
        Guid id,
        LecturaAlertaRequest request,
        CancellationToken cancellationToken)
    {
        var entity = await db.Alertas.Include(x => x.Usuario).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        if (!CanModifyReadState(entity.ToResponse())) return Forbid();
        entity.Leida = request.Leida;
        entity.LeidaAt = request.Leida ? DateTimeOffset.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(entity.ToResponse());
    }

    [Authorize(Policy = PolicyNames.GestionAcademica)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await db.Alertas.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        entity.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<Alerta> Alerts() => db.Alertas.IgnoreQueryFilters()
        .Where(x => x.DeletedAt == null);

    private static IQueryable<AlertaResponse> Project(IQueryable<Alerta> query) => query.Select(x => new AlertaResponse(
        x.Id, x.UsuarioId, x.Usuario == null ? null : x.Usuario.UserName, x.Tipo, x.Nivel,
        x.Mensaje, x.Leida, x.LeidaAt, x.CreatedAt));

    private bool CanRead(AlertaResponse alert) => !User.IsInRole(RoleNames.Docente)
        || alert.UsuarioId == User.GetUserId();

    private bool CanModifyReadState(AlertaResponse alert) => !User.IsInRole(RoleNames.Docente)
        || alert.UsuarioId == User.GetUserId();

    private static void Apply(Alerta entity, CrearAlertaRequest request)
    {
        entity.UsuarioId = request.UsuarioId;
        entity.Tipo = request.Tipo.Trim();
        entity.Nivel = NormalizeLevel(request.Nivel);
        entity.Mensaje = request.Mensaje.Trim();
    }

    private ActionResult ValidationUser() => ValidationProblem(new ValidationProblemDetails(
        new Dictionary<string, string[]> { ["usuarioId"] = ["El usuario no existe o no está activo."] }));

    public static string NormalizeLevel(string value) => value.Trim() == "Crítica" ? "Critica" : value.Trim();
}
