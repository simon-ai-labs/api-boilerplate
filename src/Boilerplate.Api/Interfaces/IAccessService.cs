namespace Boilerplate.Api.Interfaces;

/// <summary>Describes the platform access of the current request.</summary>
public interface IAccessService
{
    /// <summary>Turns the access the platform access package attached to the request into the public shape.</summary>
    /// <param name="access">The access, or <see langword="null"/> when keys are switched off.</param>
    /// <returns>The description.</returns>
    AccessResponse Describe(PlatformAccess? access);
}
