using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sicad.Api.Contracts;

public class PaginationQuery
{
    [Range(1, 100000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    [StringLength(100)]
    public string? Search { get; init; }

    public bool? Activo { get; init; }
}

public sealed record PagedResult<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int Total)
{
    public int TotalPages => Total == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public sealed record EstadoRequest([property: JsonRequired] bool Activo);

public sealed record MessageResponse(string Message);
