namespace Boilerplate.Api.Controllers;

/// <summary>
/// VAT calculation. Thin on purpose: binds the request, calls <see cref="IVatService"/>, returns
/// the result. No business logic and no <c>try</c> (AGENTS.md sections 2 and 5).
/// </summary>
[ApiController]
[Route("v1/vat")]
[Produces("application/json")]
[Tags("VAT")]
[RequirePlatformGrant(BoilerplateGrants.Vat)]
public sealed class VatController : ControllerBase
{
    private readonly IVatService service;

    /// <summary>Creates the controller.</summary>
    /// <param name="service">The VAT service.</param>
    public VatController(IVatService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        this.service = service;
    }

    /// <summary>Lists the supported VAT rates.</summary>
    /// <returns>The rates in percent.</returns>
    [HttpGet("rates")]
    [EndpointName("ListVatRates")]
    [ProducesResponseType<VatRatesResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    public ActionResult<VatRatesResponse> ListRates() => this.service.ListRates();

    /// <summary>Calculates VAT and gross amount for a net amount.</summary>
    /// <param name="request">The net amount and the rate.</param>
    /// <returns>The calculation.</returns>
    [HttpPost("calculations")]
    [EndpointName("CalculateVat")]
    [Consumes("application/json")]
    [ProducesResponseType<VatCalculationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    public ActionResult<VatCalculationResponse> Calculate([FromBody] VatCalculationRequest request) =>
        this.service.Calculate(request);
}
