using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sicad.Api.Contracts;

public sealed class UsuarioQuery : PaginationQuery
{
    public string? Rol { get; init; }
}

public sealed record CrearUsuarioRequest(
    [Required, StringLength(50, MinimumLength = 3), RegularExpression("^[A-Za-z0-9._-]+$")]
    string Username,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(128, MinimumLength = 12)] string Password,
    [Required] string Rol,
    Guid? DocenteId,
    bool Activo = true);

public sealed record ActualizarUsuarioRequest(
    [Required, StringLength(50, MinimumLength = 3), RegularExpression("^[A-Za-z0-9._-]+$")]
    string Username,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required] string Rol,
    Guid? DocenteId,
    [property: JsonRequired] bool Activo);

public sealed record ResetClaveRequest(
    [Required, StringLength(128, MinimumLength = 12)] string NuevaPassword);

public sealed record UsuarioResponse(
    Guid Id,
    string Username,
    string Email,
    string Rol,
    bool Activo,
    DateTimeOffset? UltimoAcceso,
    Guid? DocenteId,
    string? Docente,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
