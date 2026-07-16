using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = PolicyNames.Administracion)]
public sealed class UsuariosController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<UsuarioResponse>>> GetAll(
        [FromQuery] UsuarioQuery request,
        CancellationToken cancellationToken)
    {
        var query =
            from user in db.Users.AsNoTracking()
            join userRole in db.UserRoles.AsNoTracking() on user.Id equals userRole.UserId
            join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
            join teacher in db.Docentes.AsNoTracking() on user.DocenteId equals teacher.Id into teachers
            from docente in teachers.DefaultIfEmpty()
            select new { User = user, Role = role, Docente = docente };

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(x => (x.User.UserName ?? string.Empty).ToLower().Contains(search)
                || (x.User.Email ?? string.Empty).ToLower().Contains(search)
                || (x.Docente != null
                    && (x.Docente.Nombres + " " + x.Docente.Apellidos).ToLower().Contains(search)));
        }

        if (request.Activo.HasValue)
        {
            query = query.Where(x => x.User.Activo == request.Activo.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Rol))
        {
            var role = request.Rol.Trim();
            query = query.Where(x => x.Role.Name == role);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.User.UserName)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new UsuarioResponse(
                x.User.Id,
                x.User.UserName ?? string.Empty,
                x.User.Email ?? string.Empty,
                x.Role.Name ?? string.Empty,
                x.User.Activo,
                x.User.UltimoAcceso,
                x.User.DocenteId,
                x.Docente == null ? null : x.Docente.Nombres + " " + x.Docente.Apellidos,
                x.User.CreatedAt,
                x.User.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<UsuarioResponse>(items, request.Page, request.PageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UsuarioResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var response = await UserResponseById(id).SingleOrDefaultAsync(cancellationToken);
        return response is null ? NotFound() : Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioResponse>> Create(
        CrearUsuarioRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var validation = await ValidateRoleAndDocenteAsync(request.Rol, request.DocenteId, cancellationToken);
        if (validation is not null) return validation;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Username.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true,
            Activo = request.Activo,
            DocenteId = request.DocenteId
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded) return IdentityValidationProblem(createResult);

        var roleResult = await userManager.AddToRoleAsync(user, request.Rol);
        if (!roleResult.Succeeded) return IdentityValidationProblem(roleResult);

        var response = await UserResponseById(user.Id).SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UsuarioResponse>> Update(
        Guid id,
        ActualizarUsuarioRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();

        var validation = await ValidateRoleAndDocenteAsync(request.Rol, request.DocenteId, cancellationToken);
        if (validation is not null) return validation;

        var currentUserId = User.GetUserId();
        var currentRoles = await userManager.GetRolesAsync(user);
        if (id == currentUserId && (!request.Activo || request.Rol != RoleNames.Administrador))
        {
            return Conflict("No puede desactivar su propia cuenta ni retirar su propio rol Administrador.");
        }

        if (currentRoles.Contains(RoleNames.Administrador)
            && (!request.Activo || request.Rol != RoleNames.Administrador)
            && await IsLastActiveAdministratorAsync(id, cancellationToken))
        {
            return Conflict("Debe existir al menos un Administrador activo.");
        }

        user.UserName = request.Username.Trim();
        user.Email = request.Email.Trim();
        user.EmailConfirmed = true;
        user.DocenteId = request.DocenteId;
        user.Activo = request.Activo;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded) return IdentityValidationProblem(updateResult);

        if (currentRoles.Count > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded) return IdentityValidationProblem(removeResult);
        }

        var addResult = await userManager.AddToRoleAsync(user, request.Rol);
        if (!addResult.Succeeded) return IdentityValidationProblem(addResult);

        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded) return IdentityValidationProblem(stampResult);

        var response = await UserResponseById(user.Id).SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(response);
    }

    [HttpPatch("{id:guid}/estado")]
    public async Task<ActionResult<UsuarioResponse>> ChangeState(
        Guid id,
        EstadoRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count != 1)
            return Conflict("La cuenta debe tener exactamente un rol antes de cambiar su estado.");
        if (request.Activo)
        {
            var validation = await ValidateRoleAndDocenteAsync(roles[0], user.DocenteId, cancellationToken);
            if (validation is not null) return validation;
        }
        if (id == User.GetUserId() && !request.Activo)
        {
            return Conflict("No puede desactivar su propia cuenta.");
        }

        if (!request.Activo
            && await userManager.IsInRoleAsync(user, RoleNames.Administrador)
            && await IsLastActiveAdministratorAsync(id, cancellationToken))
        {
            return Conflict("Debe existir al menos un Administrador activo.");
        }

        user.Activo = request.Activo;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityValidationProblem(result);
        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded) return IdentityValidationProblem(stampResult);
        var response = await UserResponseById(id).SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(response);
    }

    [HttpPost("{id:guid}/reset-password")]
    public async Task<ActionResult<MessageResponse>> ResetPassword(
        Guid id,
        ResetClaveRequest request)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, request.NuevaPassword);
        if (!result.Succeeded) return IdentityValidationProblem(result);

        return Ok(new MessageResponse("La contraseña fue restablecida."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();
        if (id == User.GetUserId()) return Conflict("No puede eliminar su propia cuenta.");
        if (await userManager.IsInRoleAsync(user, RoleNames.Administrador)
            && await IsLastActiveAdministratorAsync(id, cancellationToken))
        {
            return Conflict("Debe existir al menos un Administrador activo.");
        }

        user.Activo = false;
        user.DeletedAt = DateTimeOffset.UtcNow;
        user.SecurityStamp = Guid.NewGuid().ToString();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded) return IdentityValidationProblem(result);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<UsuarioResponse> UserResponseById(Guid id) =>
        from user in db.Users.AsNoTracking()
        join userRole in db.UserRoles.AsNoTracking() on user.Id equals userRole.UserId
        join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
        join teacher in db.Docentes.AsNoTracking() on user.DocenteId equals teacher.Id into teachers
        from docente in teachers.DefaultIfEmpty()
        where user.Id == id
        select new UsuarioResponse(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email ?? string.Empty,
            role.Name ?? string.Empty,
            user.Activo,
            user.UltimoAcceso,
            user.DocenteId,
            docente == null ? null : docente.Nombres + " " + docente.Apellidos,
            user.CreatedAt,
            user.UpdatedAt);

    private async Task<ActionResult?> ValidateRoleAndDocenteAsync(
        string role,
        Guid? docenteId,
        CancellationToken cancellationToken)
    {
        if (!RoleNames.All.Contains(role, StringComparer.Ordinal))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["rol"] = ["El rol debe ser Administrador, Supervisor o Docente."]
            }));
        }

        if (role == RoleNames.Docente && !docenteId.HasValue)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["docenteId"] = ["Un usuario con rol Docente debe estar vinculado a un docente."]
            }));
        }

        if (docenteId.HasValue
            && !await db.Docentes.AnyAsync(x => x.Id == docenteId.Value && x.Activo, cancellationToken))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["docenteId"] = ["El docente no existe o no está activo."]
            }));
        }

        return null;
    }

    private async Task<bool> IsLastActiveAdministratorAsync(Guid excludingId, CancellationToken cancellationToken)
    {
        var activeAdmins =
            from user in db.Users
            join userRole in db.UserRoles on user.Id equals userRole.UserId
            join role in db.Roles on userRole.RoleId equals role.Id
            where user.Activo && user.Id != excludingId && role.Name == RoleNames.Administrador
            select user.Id;
        return !await activeAdmins.AnyAsync(cancellationToken);
    }

    private ObjectResult Conflict(string detail) => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Conflicto",
        detail: detail);

    private ActionResult IdentityValidationProblem(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(x => x.Code)
            .ToDictionary(x => x.Key, x => x.Select(error => error.Description).ToArray());
        return ValidationProblem(new ValidationProblemDetails(errors));
    }
}
