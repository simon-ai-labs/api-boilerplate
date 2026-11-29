namespace Boilerplate.Api.Middleware;

/// <summary>What <see cref="GlobalExceptionMiddleware"/> answers for one exception.</summary>
/// <param name="Status">The HTTP status code.</param>
/// <param name="ProblemType">The stable problem type, appended to <see cref="GlobalExceptionMiddleware.ProblemTypePrefix"/>.</param>
/// <param name="Title">The fixed summary of the problem type.</param>
/// <param name="Detail">A caller-safe description of this occurrence.</param>
/// <param name="Errors">Member errors, for a validation problem; otherwise <see langword="null"/>.</param>
internal sealed record ProblemShape(
    int Status,
    string ProblemType,
    string Title,
    string Detail,
    IDictionary<string, string[]>? Errors)
{
    /// <summary>The value of the <c>Retry-After</c> header, when the caller may retry.</summary>
    public TimeSpan? RetryAfter { get; init; }
}
