using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Services;

public interface IHorarioConflictService
{
    Task ValidateAsync(GuardarHorarioRequest request, Guid? excludingId, CancellationToken cancellationToken);
}

public sealed class HorarioConflictService(ApplicationDbContext db) : IHorarioConflictService
{
    public async Task ValidateAsync(
        GuardarHorarioRequest request,
        Guid? excludingId,
        CancellationToken cancellationToken)
    {
        if (request.HoraInicio >= request.HoraFin)
        {
            throw new ValidationException("horaInicio debe ser anterior a horaFin.");
        }

        if (!Enum.IsDefined(request.Dia))
        {
            throw new ValidationException("dia no es un valor válido.");
        }

        var relatedAreActive = await db.Grupos
            .Where(x => x.Id == request.GrupoId && x.Activo && x.Curso.Activo)
            .AnyAsync(cancellationToken)
            && await db.Docentes.AnyAsync(x => x.Id == request.DocenteId && x.Activo, cancellationToken)
            && await db.Aulas.AnyAsync(x => x.Id == request.AulaId && x.Activo, cancellationToken);

        if (!relatedAreActive)
        {
            throw new ValidationException("El grupo, curso, docente y aula deben existir y estar activos.");
        }

        if (!request.Activo)
        {
            return;
        }

        var conflicts = await db.Horarios
            .AsNoTracking()
            .Where(x => x.Activo
                && x.Dia == request.Dia
                && (!excludingId.HasValue || x.Id != excludingId.Value)
                && x.HoraInicio < request.HoraFin
                && request.HoraInicio < x.HoraFin
                && (x.DocenteId == request.DocenteId
                    || x.AulaId == request.AulaId
                    || x.GrupoId == request.GrupoId))
            .Select(x => new
            {
                x.DocenteId,
                x.AulaId,
                x.GrupoId,
                x.HoraInicio,
                x.HoraFin
            })
            .ToListAsync(cancellationToken);

        if (conflicts.Count == 0)
        {
            return;
        }

        var resources = new HashSet<string>(StringComparer.Ordinal);
        foreach (var conflict in conflicts)
        {
            if (conflict.DocenteId == request.DocenteId) resources.Add("docente");
            if (conflict.AulaId == request.AulaId) resources.Add("aula");
            if (conflict.GrupoId == request.GrupoId) resources.Add("grupo");
        }

        throw new ConflictException(
            $"El horario se cruza con otro registro activo para: {string.Join(", ", resources)}.");
    }

    public static bool TimeRangesOverlap(TimeOnly firstStart, TimeOnly firstEnd, TimeOnly secondStart, TimeOnly secondEnd)
        => firstStart < secondEnd && secondStart < firstEnd;
}
