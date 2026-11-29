namespace Boilerplate.Api.Controllers;

/// <summary>
/// The calling key as the platform sees it. Shows how product code reads the tenant: the platform
/// access package attaches <see cref="PlatformAccess"/> to every request it let through, and
/// <c>HttpContext.GetPlatformAccess()</c> returns it.
/// </summary>
[ApiController]
[Route("v1/access")]
[Produces("application/json")]
[Tags("Access")]
public sealed class AccessController : ControllerBase
{
    private readonly IAccessService service;

    /// <summary>Creates the controller.</summary>
    /// <param name="service">The access service.</param>
    public AccessController(IAccessService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        this.service = service;
    }

    /// <summary>Describes the calling API key: tenant, offer, quota and grants.</summary>
    /// <returns>The description.</returns>
    [HttpGet]
    [EndpointName("GetAccess")]
    [ProducesResponseType<AccessResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public ActionResult<AccessResponse> Get() => this.service.Describe(this.HttpContext.GetPlatformAccess());
}
