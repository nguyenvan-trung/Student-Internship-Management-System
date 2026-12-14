namespace StudentSystem.Api.Contracts.Common;

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record ApiErrorResponse(
    string Code,
    string Message,
    string TraceId,
    IDictionary<string, string[]>? Errors = null);
