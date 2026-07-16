using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController(
    ApplicationDbContext db,
    TimeProvider timeProvider,
    TimeZoneInfo applicationTimeZone) : ControllerBase
{
    [HttpGet("resumen")]
    public async Task<ActionResult<DashboardResumenResponse>> GetResumen(CancellationToken cancellationToken)
    {
        var localNow = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), applicationTimeZone);
        var today = DateOnly.FromDateTime(localNow.DateTime);
        var alertQuery = db.Alertas.Where(x => !x.Leida);
        var scheduleQuery = db.Horarios.Where(x => x.Activo);
        var attendanceQuery = db.Asistencias.Where(x => x.Fecha == today);
        int usersActive;
        int teachersActive;
        int coursesActive;
        if (User.IsInRole(RoleNames.Docente))
        {
            var userId = User.GetUserId();
            alertQuery = alertQuery.Where(x => x.UsuarioId == userId);
            var docenteId = await db.Users.Where(x => x.Id == userId)
                .Select(x => x.DocenteId).SingleOrDefaultAsync(cancellationToken);
            if (!docenteId.HasValue)
                throw new ForbiddenException("El usuario Docente no está vinculado a un perfil docente.");
            scheduleQuery = scheduleQuery.Where(x => x.DocenteId == docenteId.Value);
            attendanceQuery = attendanceQuery.Where(x => x.Horario.DocenteId == docenteId.Value);
            usersActive = 1;
            teachersActive = 1;
            coursesActive = await scheduleQuery.Select(x => x.Grupo.CursoId)
                .Distinct().CountAsync(cancellationToken);
        }
        else
        {
            usersActive = await db.Users.CountAsync(x => x.Activo, cancellationToken);
            teachersActive = await db.Docentes.CountAsync(x => x.Activo, cancellationToken);
            coursesActive = await db.Cursos.CountAsync(x => x.Activo, cancellationToken);
        }

        var response = new DashboardResumenResponse(
            usersActive,
            teachersActive,
            coursesActive,
            await scheduleQuery.CountAsync(cancellationToken),
            await attendanceQuery.CountAsync(cancellationToken),
            await alertQuery.CountAsync(cancellationToken));
        return Ok(response);
    }
}
