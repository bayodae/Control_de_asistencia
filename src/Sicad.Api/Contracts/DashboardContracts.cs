namespace Sicad.Api.Contracts;

public sealed record DashboardResumenResponse(
    int UsuariosActivos,
    int DocentesActivos,
    int CursosActivos,
    int SeccionesActivas,
    int AsistenciasHoy,
    int AlertasNoLeidas);
