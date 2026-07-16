using Sicad.Api.Domain;
using Sicad.Api.Services;

namespace Sicad.Api.UnitTests;

public sealed class AsistenciaRulesTests
{
    [Fact]
    public void ValidateTimes_RejectsExitWithoutEntry()
    {
        var error = AsistenciaRules.ValidateTimes(null, new TimeOnly(10, 0));
        Assert.NotNull(error);
        Assert.Equal("horaEntrada", error.Value.Key);
    }

    [Fact]
    public void ValidateTimes_RejectsExitBeforeEntry()
    {
        var error = AsistenciaRules.ValidateTimes(new TimeOnly(10, 0), new TimeOnly(9, 59));
        Assert.NotNull(error);
        Assert.Equal("horaSalida", error.Value.Key);
    }

    [Fact]
    public void ValidateTimes_AllowsEqualEntryAndExit()
    {
        var time = new TimeOnly(10, 0);
        Assert.Null(AsistenciaRules.ValidateTimes(time, time));
    }

    [Theory]
    [InlineData(2026, 7, 13, DiaSemana.Lunes, true)]
    [InlineData(2026, 7, 13, DiaSemana.Martes, false)]
    [InlineData(2026, 7, 12, DiaSemana.Domingo, true)]
    public void DateMatchesSchedule_UsesSpanishWeekday(
        int year, int month, int day, DiaSemana scheduleDay, bool expected)
    {
        Assert.Equal(expected,
            AsistenciaRules.DateMatchesSchedule(new DateOnly(year, month, day), scheduleDay));
    }
}
