namespace Boilerplate.Api.Domain.Exceptions;

/// <summary>
/// A request that is well-formed but breaks a business rule. Maps to <c>400</c> with the offending
/// member in <c>errors</c>, in the same shape ASP.NET Core uses for model validation.
/// </summary>
public sealed class RequestRejectedException : BoilerplateException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="member">The JSON name of the member that broke the rule.</param>
    /// <param name="message">A caller-safe description of the rule.</param>
    public RequestRejectedException(string member, string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(member);
        this.Member = member;
    }

    /// <summary>The JSON name of the member that broke the rule.</summary>
    public string Member { get; }

    /// <inheritdoc/>
    public override int StatusCode => StatusCodes.Status400BadRequest;

    /// <inheritdoc/>
    public override string ProblemType => "request-rejected";

    /// <inheritdoc/>
    public override string Title => "The request was rejected.";

    /// <summary>The member and its message in the shape of <see cref="ValidationProblemDetails.Errors"/>.</summary>
    /// <returns>One entry for <see cref="Member"/>.</returns>
    public Dictionary<string, string[]> ToValidationErrors() =>
        new(StringComparer.Ordinal) { [this.Member] = [this.Message] };
}
