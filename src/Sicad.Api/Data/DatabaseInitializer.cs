using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sicad.Api.Configuration;
using Sicad.Api.Domain;

namespace Sicad.Api.Data;

public sealed class DatabaseInitializer(
    ApplicationDbContext db,
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<ApplicationUser> userManager,
    IOptions<SeedOptions> seedOptions,
    IConfiguration configuration,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly Action<ILogger, Exception?> AdminSeedNotConfigured = LoggerMessage.Define(
        LogLevel.Information,
        new EventId(1001, nameof(AdminSeedNotConfigured)),
        "No se configuró un administrador inicial; se omite su creación.");

    private static readonly Action<ILogger, Exception?> AdminSeedCreated = LoggerMessage.Define(
        LogLevel.Information,
        new EventId(1002, nameof(AdminSeedCreated)),
        "Se creó el administrador inicial configurado mediante variables de entorno.");

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (configuration.GetValue("Database:ApplyMigrations", false))
        {
            await db.Database.MigrateAsync(cancellationToken);
        }

        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                EnsureSucceeded(roleResult, $"crear el rol {roleName}");
            }
        }

        var seed = seedOptions.Value;
        var supplied = new[] { seed.AdminEmail, seed.AdminUsername, seed.AdminPassword }
            .Count(value => !string.IsNullOrWhiteSpace(value));

        if (supplied == 0)
        {
            AdminSeedNotConfigured(logger, null);
            return;
        }

        if (supplied != 3)
        {
            throw new InvalidOperationException(
                "Para crear el administrador inicial deben configurarse Seed:AdminEmail, Seed:AdminUsername y Seed:AdminPassword.");
        }

        var existing = await userManager.FindByEmailAsync(seed.AdminEmail!);
        if (existing is not null)
        {
            var currentRoles = await userManager.GetRolesAsync(existing);
            var rolesToRemove = currentRoles.Where(x => x != RoleNames.Administrador).ToArray();
            var rolesChanged = false;
            if (rolesToRemove.Length > 0)
            {
                EnsureSucceeded(await userManager.RemoveFromRolesAsync(existing, rolesToRemove),
                    "retirar roles incompatibles del administrador inicial");
                rolesChanged = true;
            }
            if (!currentRoles.Contains(RoleNames.Administrador, StringComparer.Ordinal))
            {
                EnsureSucceeded(
                    await userManager.AddToRoleAsync(existing, RoleNames.Administrador),
                    "asignar el rol Administrador al usuario inicial");
                rolesChanged = true;
            }

            if (rolesChanged)
            {
                EnsureSucceeded(
                    await userManager.UpdateSecurityStampAsync(existing),
                    "revocar las sesiones del administrador inicial");
            }

            return;
        }

        var admin = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = seed.AdminEmail!.Trim(),
            UserName = seed.AdminUsername!.Trim(),
            EmailConfirmed = true,
            Activo = true
        };

        EnsureSucceeded(await userManager.CreateAsync(admin, seed.AdminPassword!), "crear el administrador inicial");
        EnsureSucceeded(await userManager.AddToRoleAsync(admin, RoleNames.Administrador), "asignar el rol Administrador");
        AdminSeedCreated(logger, null);
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"No se pudo {operation}: {string.Join("; ", result.Errors.Select(x => x.Description))}");
        }
    }
}
