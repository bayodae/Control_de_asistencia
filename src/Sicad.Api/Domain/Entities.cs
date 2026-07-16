using Microsoft.AspNetCore.Identity;

namespace Sicad.Api.Domain;

public abstract class AuditableEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public bool Activo { get; set; } = true;
    public DateTimeOffset? UltimoAcceso { get; set; }
    public Guid? DocenteId { get; set; }
    public Docente? Docente { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}

public sealed class Docente : AuditableEntity
{
    public string Dni { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public string? Especialidad { get; set; }
    public bool Activo { get; set; } = true;
    public ICollection<Horario> Horarios { get; set; } = [];
}

public sealed class Curso : AuditableEntity
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Semestre { get; set; }
    public int Creditos { get; set; }
    public int Horas { get; set; }
    public bool Activo { get; set; } = true;
    public ICollection<Grupo> Grupos { get; set; } = [];
}

public sealed class Aula : AuditableEntity
{
    public string Codigo { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public int Capacidad { get; set; }
    public bool Activo { get; set; } = true;
    public ICollection<Horario> Horarios { get; set; } = [];
}

public sealed class Grupo : AuditableEntity
{
    public Guid CursoId { get; set; }
    public Curso Curso { get; set; } = null!;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public ICollection<Horario> Horarios { get; set; } = [];
}

public sealed class Horario : AuditableEntity
{
    public Guid GrupoId { get; set; }
    public Grupo Grupo { get; set; } = null!;
    public Guid DocenteId { get; set; }
    public Docente Docente { get; set; } = null!;
    public Guid AulaId { get; set; }
    public Aula Aula { get; set; } = null!;
    public string Tipo { get; set; } = string.Empty;
    public DiaSemana Dia { get; set; }
    public TimeOnly HoraInicio { get; set; }
    public TimeOnly HoraFin { get; set; }
    public bool Activo { get; set; } = true;
    public ICollection<Asistencia> Asistencias { get; set; } = [];
}

public enum DiaSemana
{
    Lunes = 1,
    Martes = 2,
    Miercoles = 3,
    Jueves = 4,
    Viernes = 5,
    Sabado = 6,
    Domingo = 7
}

public sealed class Asistencia : AuditableEntity
{
    public Guid HorarioId { get; set; }
    public Horario Horario { get; set; } = null!;
    public DateOnly Fecha { get; set; }
    public TimeOnly? HoraEntrada { get; set; }
    public TimeOnly? HoraSalida { get; set; }
    public string Origen { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string? Observacion { get; set; }
    public Guid RegistradoPorId { get; set; }
    public ApplicationUser RegistradoPor { get; set; } = null!;
}

public sealed class Alerta : AuditableEntity
{
    public Guid? UsuarioId { get; set; }
    public ApplicationUser? Usuario { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Nivel { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTimeOffset? LeidaAt { get; set; }
}
