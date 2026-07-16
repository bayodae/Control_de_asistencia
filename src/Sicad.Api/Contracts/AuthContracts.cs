using System.ComponentModel.DataAnnotations;

namespace Sicad.Api.Contracts;

public sealed record LoginRequest(
    [Required, StringLength(256)] string UsuarioOEmail,
    [Required, StringLength(128, MinimumLength = 8)] string Password);

public sealed record CambiarClaveRequest(
    [Required, StringLength(128)] string PasswordActual,
    [Required, StringLength(128, MinimumLength = 12)] string PasswordNueva);

public sealed record UsuarioSesionResponse(
    Guid Id,
    string Username,
    string Email,
    string Rol,
    bool Activo,
    DateTimeOffset? UltimoAcceso,
    Guid? DocenteId,
    string? Docente);

public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, UsuarioSesionResponse Usuario);
