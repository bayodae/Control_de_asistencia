namespace Sicad.Api.Contracts;

public sealed record UsuarioOpcionResponse(Guid Id, string Username, Guid? DocenteId, string? Docente);
