namespace Boilerplate.Api.Services;

/// <summary>The default <see cref="IAccessService"/>.</summary>
public sealed class AccessService : IAccessService
{
    /// <inheritdoc/>
    public AccessResponse Describe(PlatformAccess? access) => access is null
        ? new AccessResponse(false, null, null, null, null, null, [])
        : new AccessResponse(
            true,
            access.TenantId,
            access.ProductCode,
            access.OfferCode,
            access.MonthlyQuota,
            access.ValidUntilUtc,
            [.. access.Grants.Order(StringComparer.Ordinal)]);
}
