using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/usuarios/opciones")]
[Authorize(Policy = PolicyNames.GestionAcademica)]
public sealed class UsuarioOpcionesController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<UsuarioOpcionResponse>>> Get(
        [FromQuery] PaginationQuery request,
        CancellationToken cancellationToken)
    {
        var query =
            from user in db.Users.AsNoTracking()
            join teacher in db.Docentes.AsNoTracking() on user.DocenteId equals teacher.Id into teachers
            from docente in teachers.DefaultIfEmpty()
            where user.Activo
            select new { User = user, Docente = docente };

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => (x.User.UserName ?? string.Empty).ToLower().Contains(search)
                || (x.Docente != null
                    && (x.Docente.Nombres + " " + x.Docente.Apellidos).ToLower().Contains(search)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.User.UserName)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new UsuarioOpcionResponse(
                x.User.Id,
                x.User.UserName ?? string.Empty,
                x.User.DocenteId,
                x.Docente == null ? null : x.Docente.Nombres + " " + x.Docente.Apellidos))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<UsuarioOpcionResponse>(items, request.Page, request.PageSize, total));
    }
}
