namespace Sicad.Api.Infrastructure;

public sealed class ConflictException(string message) : Exception(message);

public sealed class ForbiddenException(string message) : Exception(message);
