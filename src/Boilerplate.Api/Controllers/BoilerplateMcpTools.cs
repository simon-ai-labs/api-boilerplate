namespace Boilerplate.Api.Controllers;

/// <summary>
/// The VAT operations as MCP tools at <c>/mcp</c>. A controller in another transport: each tool
/// binds its arguments and calls the same <see cref="IVatService"/> as <see cref="VatController"/>.
/// A <see cref="BoilerplateException"/> becomes a tool error in <see cref="McpToolErrorFilter"/>; the
/// grant below is enforced per tool by <see cref="McpPlatformAccessFilter"/>.
/// </summary>
[McpServerToolType]
[RequirePlatformGrant(BoilerplateGrants.Vat)]
public static class BoilerplateMcpTools
{
    /// <summary>Lists the supported VAT rates.</summary>
    /// <param name="service">The VAT service.</param>
    /// <returns>The rates.</returns>
    [McpServerTool(Name = "list_vat_rates", Title = "List VAT rates", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the German VAT rates in percent that calculate_vat accepts.")]
    public static VatRatesResponse ListRates([FromServices] IVatService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ListRates();
    }

    /// <summary>Calculates VAT and gross amount.</summary>
    /// <param name="netAmount">The net amount.</param>
    /// <param name="ratePercent">The rate.</param>
    /// <param name="service">The VAT service.</param>
    /// <returns>The calculation.</returns>
    [McpServerTool(Name = "calculate_vat", Title = "Calculate VAT", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Calculates the VAT and the gross amount for a net amount in EUR, rounded commercially to cents.")]
    public static VatCalculationResponse Calculate(
        [Description("The net amount in EUR with at most two decimal places, for example 100.00.")] decimal netAmount,
        [Description("The VAT rate in percent, one of the values list_vat_rates returns, for example 19.")] decimal ratePercent,
        [FromServices] IVatService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.Calculate(new VatCalculationRequest { NetAmount = netAmount, RatePercent = ratePercent });
    }
}
