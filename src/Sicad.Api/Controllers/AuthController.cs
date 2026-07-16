using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Sicad.Api.Contracts;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;
using Sicad.Api.Services;

namespace Sicad.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db,
    IJwtTokenService tokenService,
    ILogger<AuthController> logger) : ControllerBase
{
    private const int AccessFailureRetryLimit = 5;
    private static readonly Action<ILogger, Guid, string, Exception?> AccessFailureNotRecorded =
        LoggerMessage.Define<Guid, string>(
            LogLevel.Warning,
            new EventId(3001, nameof(AccessFailureNotRecorded)),
            "No se pudo registrar un intento de acceso fallido para {UserId}. Códigos: {ErrorCodes}");

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LoginResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var identifier = request.UsuarioOEmail.Trim();
        var userByName = await userManager.FindByNameAsync(identifier);
        var userByEmail = identifier.Contains('@')
            ? await userManager.FindByEmailAsync(identifier)
            : null;
        if (userByName is not null && userByEmail is not null && userByName.Id != userByEmail.Id)
        {
            return UnauthorizedProblem();
        }
        var user = userByName ?? userByEmail;

        if (user is null || !user.Activo || user.DeletedAt is not null)
        {
            return UnauthorizedProblem();
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return UnauthorizedProblem();
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            var accessFailureResult = await RecordAccessFailureAsync(user, cancellationToken);
            if (!accessFailureResult.Succeeded)
            {
                AccessFailureNotRecorded(logger, user.Id,
                    string.Join(",", accessFailureResult.Errors.Select(x => x.Code)), null);
            }
            return UnauthorizedProblem();
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count != 1)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Configuración de cuenta inválida",
                detail: "La cuenta debe tener exactamente un rol de acceso asignado.");
        }
        var role = roles[0];

        var resetResult = await userManager.ResetAccessFailedCountAsync(user);
        if (!resetResult.Succeeded) return LoginStateConflict();
        user.UltimoAcceso = DateTimeOffset.UtcNow;
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded) return LoginStateConflict();

        string? docente = null;
        if (user.DocenteId.HasValue)
        {
            docente = await db.Docentes.AsNoTracking()
                .Where(x => x.Id == user.DocenteId.Value)
                .Select(x => x.Nombres + " " + x.Apellidos)
                .SingleOrDefaultAsync(cancellationToken);
        }

        return Ok(tokenService.Create(user, role, docente));
    }

    [HttpGet("me")]
    public async Task<ActionResult<UsuarioSesionResponse>> Me(CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(User.GetUserId().ToString());
        if (user is null || !user.Activo)
        {
            return Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count != 1)
        {
            return Problem(statusCode: StatusCodes.Status403Forbidden,
                title: "Configuración de cuenta inválida",
                detail: "La cuenta debe tener exactamente un rol de acceso asignado.");
        }
        var role = roles[0];
        var docente = user.DocenteId.HasValue
            ? await db.Docentes.AsNoTracking()
                .Where(x => x.Id == user.DocenteId)
                .Select(x => x.Nombres + " " + x.Apellidos)
                .SingleOrDefaultAsync(cancellationToken)
            : null;

        return Ok(new UsuarioSesionResponse(
            user.Id, user.UserName ?? string.Empty, user.Email ?? string.Empty,
            role, user.Activo, user.UltimoAcceso, user.DocenteId, docente));
    }

    [HttpPost("cambiar-clave")]
    public async Task<ActionResult<MessageResponse>> CambiarClave(CambiarClaveRequest request)
    {
        var user = await userManager.FindByIdAsync(User.GetUserId().ToString());
        if (user is null || !user.Activo)
        {
            return Unauthorized();
        }

        var result = await userManager.ChangePasswordAsync(user, request.PasswordActual, request.PasswordNueva);
        if (!result.Succeeded)
        {
            return IdentityValidationProblem(result);
        }

        return Ok(new MessageResponse("La contraseña fue actualizada."));
    }

    private async Task<IdentityResult> RecordAccessFailureAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < AccessFailureRetryLimit; attempt++)
        {
            var result = await userManager.AccessFailedAsync(user);
            if (result.Succeeded || !IsConcurrencyFailure(result)) return result;
            if (attempt == AccessFailureRetryLimit - 1) return result;

            var userId = user.Id;
            db.Entry(user).State = EntityState.Detached;
            var refreshedUser = await db.Users.IgnoreQueryFilters()
                .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

            if (refreshedUser is null || !refreshedUser.Activo || refreshedUser.DeletedAt is not null
                || await userManager.IsLockedOutAsync(refreshedUser))
            {
                return IdentityResult.Success;
            }

            user = refreshedUser;
        }

        return IdentityResult.Failed(userManager.ErrorDescriber.ConcurrencyFailure());
    }

    private bool IsConcurrencyFailure(IdentityResult result)
    {
        var concurrencyCode = userManager.ErrorDescriber.ConcurrencyFailure().Code;
        return result.Errors.Any(error =>
            string.Equals(error.Code, concurrencyCode, StringComparison.Ordinal));
    }

    private ObjectResult UnauthorizedProblem() => Problem(
        statusCode: StatusCodes.Status401Unauthorized,
        title: "Credenciales inválidas",
        detail: "El usuario o la contraseña no son válidos.");

    private ObjectResult LoginStateConflict() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "La cuenta cambió durante el acceso",
        detail: "No se pudo completar el inicio de sesión. Inténtelo nuevamente.");

    private ActionResult IdentityValidationProblem(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(x => x.Code)
            .ToDictionary(x => x.Key, x => x.Select(error => error.Description).ToArray());
        return ValidationProblem(new ValidationProblemDetails(errors));
    }
}
