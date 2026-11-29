namespace Boilerplate.Api.Dtos;

/// <summary>What the platform said about the calling API key.</summary>
/// <param name="KeysEnabled">Whether this deployment checks API keys at all.</param>
/// <param name="TenantId">The tenant the key belongs to.</param>
/// <param name="ProductCode">The product the key is entitled to.</param>
/// <param name="OfferCode">The offer (plan) of the entitlement.</param>
/// <param name="MonthlyQuota">The calls per month the offer includes, if limited.</param>
/// <param name="ValidUntilUtc">When the entitlement ends, if it does.</param>
/// <param name="Grants">The business scopes the key holds, sorted.</param>
public sealed record AccessResponse(
    bool KeysEnabled,
    Guid? TenantId,
    string? ProductCode,
    string? OfferCode,
    int? MonthlyQuota,
    DateTimeOffset? ValidUntilUtc,
    IReadOnlyList<string> Grants);
