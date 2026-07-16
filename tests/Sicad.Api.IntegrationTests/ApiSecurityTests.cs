using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Services;

namespace Sicad.Api.IntegrationTests;

public sealed class ApiSecurityTests(SicadApiFactory factory) : IClassFixture<SicadApiFactory>
{
    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsProblemDetails401()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/cursos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task SeededAdministrator_CanLogin_AndValidationReturns400()
    {
        using var client = factory.CreateClient();
        var token = await Login(client, SicadApiFactory.AdminEmail, SicadApiFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PostAsJsonAsync("/api/cursos", new
        {
            codigo = "BAD-1",
            nombre = "Curso inválido",
            semestre = 0,
            creditos = 0,
            horas = 0,
            activo = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var missingState = await client.PatchAsJsonAsync(
            $"/api/usuarios/{Guid.NewGuid()}/estado", new { });
        Assert.Equal(HttpStatusCode.BadRequest, missingState.StatusCode);
    }

    [Fact]
    public async Task LockedAccount_LoginReturnsTheSameGenericUnauthorizedAsUnknownAccount()
    {
        using var client = factory.CreateClient();
        const string email = "locked.integration@example.edu";
        var userId = await CreateRoleUser(email, "locked.integration", RoleNames.Supervisor);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = Assert.IsType<ApplicationUser>(await manager.FindByIdAsync(userId.ToString()));
            Assert.True((await manager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(10))).Succeeded);
        }

        using var unknownResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            usuarioOEmail = "unknown.integration@example.edu",
            password = "Invalid-Password-2026!"
        });
        using var lockedResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            usuarioOEmail = email,
            password = "Invalid-Password-2026!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, unknownResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, lockedResponse.StatusCode);
        Assert.Equal(
            await unknownResponse.Content.ReadFromJsonAsync<LoginProblem>(),
            await lockedResponse.Content.ReadFromJsonAsync<LoginProblem>());
    }

    [Fact]
    public async Task InvalidPassword_PersistsTheAccessFailure()
    {
        using var client = factory.CreateClient();
        const string email = "failed-access.integration@example.edu";
        var userId = await CreateRoleUser(email, "failed-access.integration", RoleNames.Supervisor);

        using var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            usuarioOEmail = email,
            password = "Invalid-Password-2026!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = Assert.IsType<ApplicationUser>(await manager.FindByIdAsync(userId.ToString()));
        Assert.Equal(1, user.AccessFailedCount);
    }

    [Fact]
    public async Task DocenteRole_CannotCreateSchedule()
    {
        using var client = factory.CreateClient();
        const string email = "docente.integration@example.edu";
        const string password = "Docente-Integration-2026!";
        await CreateTeacherUser(email, password);
        var token = await Login(client, email, password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PostAsJsonAsync("/api/secciones", new
        {
            grupoId = Guid.NewGuid(),
            docenteId = Guid.NewGuid(),
            aulaId = Guid.NewGuid(),
            tipo = "Teoria",
            dia = "Lunes",
            horaInicio = "08:00:00",
            horaFin = "10:00:00",
            activo = true
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task DocenteRole_OnlyReadsOwnSchedulesAndAssignedAlerts()
    {
        using var client = factory.CreateClient();
        var teacher = await CreateTeacherUser(
            "alcance.docente@example.edu",
            "Docente-Alcance-2026!",
            "alcance.docente",
            "12345678",
            "DOC-SCOPE");

        Guid ownScheduleId;
        Guid ownAlertId;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var otherAlertUserId = await db.Users
                .Where(x => x.Email == SicadApiFactory.AdminEmail)
                .Select(x => x.Id)
                .SingleAsync();
            var course = new Curso
            {
                Codigo = "CUR-SCOPE",
                Nombre = "Curso de alcance",
                Semestre = 1,
                Creditos = 3,
                Horas = 4,
                Activo = true
            };
            var ownGroup = new Grupo { Curso = course, Nombre = "A", Activo = true };
            var otherGroup = new Grupo { Curso = course, Nombre = "B", Activo = true };
            var room = new Aula { Codigo = "A-SCOPE", Tipo = "Aula", Capacidad = 40, Activo = true };
            var otherTeacher = new Docente
            {
                Dni = "11223344",
                Codigo = "DOC-OTHER",
                Nombres = "Otra",
                Apellidos = "Docente",
                Correo = "otra.docente@example.edu",
                Categoria = "Contratada",
                Activo = true
            };
            var ownSchedule = new Horario
            {
                Grupo = ownGroup,
                DocenteId = teacher.DocenteId,
                Aula = room,
                Tipo = "Teoria",
                Dia = DiaSemana.Lunes,
                HoraInicio = new TimeOnly(8, 0),
                HoraFin = new TimeOnly(10, 0),
                Activo = true
            };
            var otherSchedule = new Horario
            {
                Grupo = otherGroup,
                Docente = otherTeacher,
                Aula = room,
                Tipo = "Teoria",
                Dia = DiaSemana.Martes,
                HoraInicio = new TimeOnly(8, 0),
                HoraFin = new TimeOnly(10, 0),
                Activo = true
            };
            var ownAlert = new Alerta
            {
                UsuarioId = teacher.UserId,
                Tipo = "Horario",
                Nivel = "Informativa",
                Mensaje = "Alerta asignada"
            };
            db.AddRange(course, ownGroup, otherGroup, room, otherTeacher, ownSchedule, otherSchedule,
                ownAlert,
                new Alerta { Tipo = "Sistema", Nivel = "Informativa", Mensaje = "Solo gestión" },
                new Alerta
                {
                    UsuarioId = otherAlertUserId,
                    Tipo = "Horario",
                    Nivel = "Advertencia",
                    Mensaje = "Alerta ajena"
                });
            await db.SaveChangesAsync();
            ownScheduleId = ownSchedule.Id;
            ownAlertId = ownAlert.Id;
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await CreateToken(teacher.UserId));

        using var teachersResponse = await client.GetAsync("/api/docentes");
        Assert.Equal(HttpStatusCode.Forbidden, teachersResponse.StatusCode);

        var schedules = await client.GetFromJsonAsync<PagedIds>("/api/secciones?pageSize=100");
        var schedule = Assert.Single(Assert.IsType<PagedIds>(schedules).Items);
        Assert.Equal(ownScheduleId, schedule.Id);

        var alerts = await client.GetFromJsonAsync<PagedIds>("/api/alertas?pageSize=100");
        var alert = Assert.Single(Assert.IsType<PagedIds>(alerts).Items);
        Assert.Equal(ownAlertId, alert.Id);
    }

    [Fact]
    public async Task SupervisorRole_CannotManageUsers_ButCanManageAcademicCatalogs()
    {
        using var client = factory.CreateClient();
        var userId = await CreateRoleUser(
            "supervisor.integration@example.edu", "supervisor.integration", RoleNames.Supervisor);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await CreateToken(userId));

        using var usersResponse = await client.GetAsync("/api/usuarios");
        Assert.Equal(HttpStatusCode.Forbidden, usersResponse.StatusCode);

        using var courseResponse = await client.PostAsJsonAsync("/api/cursos", new
        {
            codigo = "SUP-101",
            nombre = "Curso gestionado por supervisor",
            semestre = 1,
            creditos = 3,
            horas = 4,
            activo = true
        });
        Assert.Equal(HttpStatusCode.Created, courseResponse.StatusCode);
    }

    [Fact]
    public async Task DeactivatedAccount_RevokesPreviouslyIssuedToken()
    {
        using var client = factory.CreateClient();
        var userId = await CreateRoleUser(
            "revocado.integration@example.edu", "revocado.integration", RoleNames.Supervisor);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await CreateToken(userId));

        using var before = await client.GetAsync("/api/cursos");
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = Assert.IsType<ApplicationUser>(await manager.FindByIdAsync(userId.ToString()));
            user.Activo = false;
            Assert.True((await manager.UpdateAsync(user)).Succeeded);
            Assert.True((await manager.UpdateSecurityStampAsync(user)).Succeeded);
        }

        using var after = await client.GetAsync("/api/cursos");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        Assert.Equal("application/problem+json", after.Content.Headers.ContentType?.MediaType);
    }

    private async Task<(Guid UserId, Guid DocenteId)> CreateTeacherUser(
        string email,
        string password,
        string username = "docente.integration",
        string dni = "87654321",
        string code = "DOC-INT")
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var existing = await manager.FindByEmailAsync(email);
        if (existing is not null)
            return (existing.Id, Assert.IsType<Guid>(existing.DocenteId));

        var docente = new Docente
        {
            Dni = dni,
            Codigo = code,
            Nombres = "Docente",
            Apellidos = "Integración",
            Correo = email,
            Categoria = "Contratado",
            Activo = true
        };
        db.Docentes.Add(docente);
        await db.SaveChangesAsync();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = username,
            Email = email,
            EmailConfirmed = true,
            Activo = true,
            DocenteId = docente.Id
        };
        Assert.True((await manager.CreateAsync(user, password)).Succeeded);
        Assert.True((await manager.AddToRoleAsync(user, RoleNames.Docente)).Succeeded);
        return (user.Id, docente.Id);
    }

    private async Task<Guid> CreateRoleUser(string email, string username, string role)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var existing = await manager.FindByEmailAsync(email);
        if (existing is not null) return existing.Id;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = username,
            Email = email,
            EmailConfirmed = true,
            Activo = true
        };
        Assert.True((await manager.CreateAsync(user, "Role-Integration-2026!")).Succeeded);
        Assert.True((await manager.AddToRoleAsync(user, role)).Succeeded);
        return user.Id;
    }

    private async Task<string> CreateToken(Guid userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        var user = Assert.IsType<ApplicationUser>(await manager.FindByIdAsync(userId.ToString()));
        var role = Assert.Single(await manager.GetRolesAsync(user));
        return tokenService.Create(user, role, null).Token;
    }

    private static async Task<string> Login(HttpClient client, string identifier, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            usuarioOEmail = identifier,
            password
        });
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LoginPayload>();
        return Assert.IsType<string>(payload?.Token);
    }

    private sealed record LoginPayload(string Token);
    private sealed record LoginProblem(string Title, string Detail);
    private sealed record IdPayload(Guid Id);
    private sealed record PagedIds(IReadOnlyCollection<IdPayload> Items, int Total);
}
