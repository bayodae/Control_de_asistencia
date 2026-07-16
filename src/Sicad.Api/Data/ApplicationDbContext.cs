using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Domain;

namespace Sicad.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Docente> Docentes => Set<Docente>();
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Aula> Aulas => Set<Aula>();
    public DbSet<Grupo> Grupos => Set<Grupo>();
    public DbSet<Horario> Horarios => Set<Horario>();
    public DbSet<Asistencia> Asistencias => Set<Asistencia>();
    public DbSet<Alerta> Alertas => Set<Alerta>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("sicad");

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Usuarios");
            entity.Property(x => x.UserName).HasMaxLength(50);
            entity.Property(x => x.NormalizedUserName).HasMaxLength(50);
            entity.Property(x => x.Email).HasMaxLength(256);
            entity.HasIndex(x => x.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("EmailIndex")
                .HasFilter("\"NormalizedEmail\" IS NOT NULL AND \"DeletedAt\" IS NULL");
            entity.HasIndex(x => x.NormalizedUserName)
                .IsUnique()
                .HasDatabaseName("UserNameIndex")
                .HasFilter("\"NormalizedUserName\" IS NOT NULL AND \"DeletedAt\" IS NULL");
            entity.HasQueryFilter(x => x.DeletedAt == null);
            entity.HasOne(x => x.Docente)
                .WithOne()
                .HasForeignKey<ApplicationUser>(x => x.DocenteId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DocenteId)
                .IsUnique()
                .HasFilter("\"DocenteId\" IS NOT NULL AND \"DeletedAt\" IS NULL");
        });

        builder.Entity<IdentityRole<Guid>>().ToTable("Roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UsuarioRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UsuarioClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UsuarioLogins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RolClaims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UsuarioTokens");

        builder.Entity<Docente>(entity =>
        {
            entity.ToTable("Docentes", table =>
            {
                table.HasCheckConstraint("CK_Docentes_Dni", "length(\"Dni\") = 8 AND \"Dni\" ~ '^[0-9]+$'");
            });
            entity.Property(x => x.Dni).HasMaxLength(8);
            entity.Property(x => x.Codigo).HasMaxLength(20);
            entity.Property(x => x.Nombres).HasMaxLength(100);
            entity.Property(x => x.Apellidos).HasMaxLength(100);
            entity.Property(x => x.Correo).HasMaxLength(256);
            entity.Property(x => x.Telefono).HasMaxLength(16);
            entity.Property(x => x.Categoria).HasMaxLength(60);
            entity.Property(x => x.Especialidad).HasMaxLength(120);
            entity.HasIndex(x => x.Dni).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasIndex(x => x.Codigo).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasIndex(x => x.Correo).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Curso>(entity =>
        {
            entity.ToTable("Cursos", table =>
            {
                table.HasCheckConstraint("CK_Cursos_Semestre", "\"Semestre\" BETWEEN 1 AND 20");
                table.HasCheckConstraint("CK_Cursos_Creditos", "\"Creditos\" BETWEEN 1 AND 10");
                table.HasCheckConstraint("CK_Cursos_Horas", "\"Horas\" BETWEEN 1 AND 20");
            });
            entity.Property(x => x.Codigo).HasMaxLength(20);
            entity.Property(x => x.Nombre).HasMaxLength(160);
            entity.HasIndex(x => x.Codigo).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Aula>(entity =>
        {
            entity.ToTable("Aulas", table =>
            {
                table.HasCheckConstraint("CK_Aulas_Capacidad", "\"Capacidad\" BETWEEN 1 AND 1000");
            });
            entity.Property(x => x.Codigo).HasMaxLength(20);
            entity.Property(x => x.Tipo).HasMaxLength(60);
            entity.HasIndex(x => x.Codigo).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Grupo>(entity =>
        {
            entity.ToTable("Grupos");
            entity.Property(x => x.Nombre).HasMaxLength(30);
            entity.HasIndex(x => new { x.CursoId, x.Nombre }).IsUnique()
                .HasFilter("\"DeletedAt\" IS NULL");
            entity.HasOne(x => x.Curso).WithMany(x => x.Grupos)
                .HasForeignKey(x => x.CursoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Horario>(entity =>
        {
            entity.ToTable("Horarios", table =>
            {
                table.HasCheckConstraint("CK_Horarios_Horas", "\"HoraInicio\" < \"HoraFin\"");
                table.HasCheckConstraint("CK_Horarios_Dia", "\"Dia\" BETWEEN 1 AND 7");
                table.HasCheckConstraint("CK_Horarios_Tipo",
                    "\"Tipo\" IN ('Teoria', 'Practica', 'Laboratorio')");
            });
            entity.Property(x => x.Tipo).HasMaxLength(30);
            entity.HasIndex(x => new { x.Dia, x.HoraInicio, x.HoraFin });
            entity.HasOne(x => x.Grupo).WithMany(x => x.Horarios)
                .HasForeignKey(x => x.GrupoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Docente).WithMany(x => x.Horarios)
                .HasForeignKey(x => x.DocenteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Aula).WithMany(x => x.Horarios)
                .HasForeignKey(x => x.AulaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Asistencia>(entity =>
        {
            entity.ToTable("Asistencias", table =>
            {
                table.HasCheckConstraint("CK_Asistencias_Horas",
                    "\"HoraSalida\" IS NULL OR (\"HoraEntrada\" IS NOT NULL AND \"HoraSalida\" >= \"HoraEntrada\")");
                table.HasCheckConstraint("CK_Asistencias_Origen",
                    "\"Origen\" IN ('Manual', 'Dispositivo', 'Importacion')");
                table.HasCheckConstraint("CK_Asistencias_Estado",
                    "\"Estado\" IN ('Presente', 'Ausente', 'Tardanza', 'Justificado')");
            });
            entity.Property(x => x.Estado).HasMaxLength(30);
            entity.Property(x => x.Origen).HasMaxLength(30);
            entity.Property(x => x.Observacion).HasMaxLength(500);
            entity.HasIndex(x => new { x.HorarioId, x.Fecha }).IsUnique()
                .HasFilter("\"DeletedAt\" IS NULL");
            entity.HasOne(x => x.Horario).WithMany(x => x.Asistencias)
                .HasForeignKey(x => x.HorarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.RegistradoPor).WithMany()
                .HasForeignKey(x => x.RegistradoPorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Alerta>(entity =>
        {
            entity.ToTable("Alertas", table =>
            {
                table.HasCheckConstraint("CK_Alertas_Nivel",
                    "\"Nivel\" IN ('Informativa', 'Advertencia', 'Critica')");
            });
            entity.Property(x => x.Tipo).HasMaxLength(50);
            entity.Property(x => x.Nivel).HasMaxLength(30);
            entity.Property(x => x.Mensaje).HasMaxLength(1000);
            entity.HasOne(x => x.Usuario).WithMany()
                .HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }

        foreach (var entry in ChangeTracker.Entries<ApplicationUser>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
