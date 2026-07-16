using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Sicad.Api.Infrastructure;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    private static readonly Action<ILogger, string, string, int, Exception?> RequestRejected =
        LoggerMessage.Define<string, string, int>(
            LogLevel.Warning,
            new EventId(2001, nameof(RequestRejected)),
            "Solicitud rechazada al procesar {Method} {Path} con estado {StatusCode}");

    private static readonly Action<ILogger, string, string, Exception?> UnhandledRequestError =
        LoggerMessage.Define<string, string>(
            LogLevel.Error,
            new EventId(2002, nameof(UnhandledRequestError)),
            "Error no controlado al procesar {Method} {Path}");

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Solicitud inválida", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflicto", exception.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Acceso denegado", exception.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Conflicto de concurrencia",
                "El registro fue modificado por otro proceso. Recargue los datos e inténtelo nuevamente."),
            DbUpdateException
            {
                InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
            } => (StatusCodes.Status409Conflict, "Conflicto de concurrencia",
                "Otra operación modificó los datos al mismo tiempo. Inténtelo nuevamente."),
            PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } =>
                (StatusCodes.Status409Conflict, "Conflicto de concurrencia",
                    "Otra operación modificó los datos al mismo tiempo. Inténtelo nuevamente."),
            DbUpdateException => (StatusCodes.Status409Conflict, "Conflicto de integridad",
                "La operación viola una restricción de integridad o unicidad."),
            _ => (StatusCodes.Status500InternalServerError, "Error interno",
                "Ocurrió un error inesperado al procesar la solicitud.")
        };

        if (status >= StatusCodes.Status500InternalServerError)
        {
            UnhandledRequestError(logger, httpContext.Request.Method, httpContext.Request.Path, exception);
        }
        else
        {
            RequestRejected(logger, httpContext.Request.Method, httpContext.Request.Path, status, exception);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = environment.IsDevelopment() || status < 500 ? detail :
                    "Ocurrió un error inesperado al procesar la solicitud.",
                Instance = httpContext.Request.Path
            },
            Exception = exception
        });
    }
}
