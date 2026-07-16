using Sicad.Api.Domain;

namespace Sicad.Api.Services;

public static class AsistenciaRules
{
    public static (string Key, string Message)? ValidateTimes(TimeOnly? entrada, TimeOnly? salida)
    {
        if (salida.HasValue && !entrada.HasValue)
            return ("horaEntrada", "horaEntrada es obligatoria cuando se registra horaSalida.");
        if (entrada.HasValue && salida.HasValue && salida.Value < entrada.Value)
            return ("horaSalida", "horaSalida debe ser igual o posterior a horaEntrada.");
        return null;
    }

    public static bool DateMatchesSchedule(DateOnly date, DiaSemana scheduleDay)
    {
        var weekday = date.DayOfWeek == DayOfWeek.Sunday
            ? DiaSemana.Domingo
            : (DiaSemana)(int)date.DayOfWeek;
        return weekday == scheduleDay;
    }
}
