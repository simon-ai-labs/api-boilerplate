namespace Boilerplate.Api.Domain.Exceptions;

/// <summary>
/// Base of every exception this service authors on purpose. The central
/// <see cref="GlobalExceptionMiddleware"/> turns it into a problem document with the status code
/// and problem type it names; its message is written so that it is safe to show to a caller.
/// </summary>
public abstract class BoilerplateException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="message">A caller-safe description of what went wrong.</param>
    protected BoilerplateException(string message)
        : base(message)
    {
    }

    /// <summary>The HTTP status code the failure maps to.</summary>
    public abstract int StatusCode { get; }

    /// <summary>The stable, machine-readable problem type, for example <c>request-rejected</c>.</summary>
    public abstract string ProblemType { get; }

    /// <summary>A short, human-readable summary that does not change between occurrences.</summary>
    public abstract string Title { get; }
}
