namespace Sicad.Api.Domain;

public static class RoleNames
{
    public const string Administrador = "Administrador";
    public const string Supervisor = "Supervisor";
    public const string Docente = "Docente";

    public static readonly string[] All = [Administrador, Supervisor, Docente];
}

public static class PolicyNames
{
    public const string Administracion = "Administracion";
    public const string GestionAcademica = "GestionAcademica";
    public const string RegistroAsistencia = "RegistroAsistencia";
}
