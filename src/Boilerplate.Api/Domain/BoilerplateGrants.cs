namespace Boilerplate.Api.Domain;

/// <summary>
/// The business scopes (grants) this product sells. The platform decides which grants a key
/// holds: the offer of the tenant's entitlement lists them, and a key may be narrowed to a subset.
/// An endpoint or MCP tool marked with <see cref="RequirePlatformGrantAttribute"/> is served only
/// to a key that holds one of the named grants.
/// </summary>
public static class BoilerplateGrants
{
    /// <summary>VAT calculation (<c>/v1/vat/*</c> and the VAT MCP tools).</summary>
    public const string Vat = "vat";

    /// <summary>Every grant the product sells, for the platform's offer configuration.</summary>
    public static IReadOnlyList<string> Sellable { get; } = [Vat];
}
