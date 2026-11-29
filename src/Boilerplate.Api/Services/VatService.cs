namespace Boilerplate.Api.Services;

/// <summary>The default <see cref="IVatService"/>.</summary>
public sealed class VatService : IVatService
{
    private static readonly decimal[] Rates = [0m, 7m, 19m];

    /// <inheritdoc/>
    public VatRatesResponse ListRates() => new(Rates);

    /// <inheritdoc/>
    public VatCalculationResponse Calculate(VatCalculationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Model validation guarantees both values on the REST route; the MCP tool builds the
        // request itself, so the service does not rely on the binder.
        decimal net = request.NetAmount ?? throw new RequestRejectedException("netAmount", "The net amount is required.");
        decimal rate = request.RatePercent ?? throw new RequestRejectedException("ratePercent", "The VAT rate is required.");

        if (net < 0m)
        {
            throw new RequestRejectedException("netAmount", "The net amount must not be negative.");
        }

        if (decimal.Round(net, 2) != net)
        {
            throw new RequestRejectedException("netAmount", "The net amount must not have more than two decimal places.");
        }

        if (!Rates.Contains(rate))
        {
            throw new RequestRejectedException(
                "ratePercent",
                string.Create(CultureInfo.InvariantCulture, $"The VAT rate must be one of {string.Join(", ", Rates)}."));
        }

        decimal vat = decimal.Round(net * rate / 100m, 2, MidpointRounding.AwayFromZero);
        return new VatCalculationResponse(net, rate, vat, net + vat);
    }
}
