using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sicad.Api.Contracts;

public sealed class DocenteQuery : PaginationQuery
{
    public string? Categoria { get; init; }
}

public sealed record GuardarDocenteRequest(
    [Required, RegularExpression(@"^\d{8}$")] string Dni,
    [Required, StringLength(20)] string Codigo,
    [Required, StringLength(100)] string Nombres,
    [Required, StringLength(100)] string Apellidos,
    [Required, EmailAddress, StringLength(256)] string Correo,
    [RegularExpression(@"^\+?[0-9 ]{7,15}$")] string? Telefono,
    [Required, StringLength(60)] string Categoria,
    [StringLength(120)] string? Especialidad,
    [property: JsonRequired] bool Activo);

public sealed record DocenteResponse(
    Guid Id,
    string Dni,
    string Codigo,
    string Nombres,
    string Apellidos,
    string NombreCompleto,
    string Correo,
    string? Telefono,
    string Categoria,
    string? Especialidad,
    bool Activo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
