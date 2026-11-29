namespace Boilerplate.Api.Interfaces;

/// <summary>Calculates German VAT. The sample slice of the boilerplate: replace it with your own.</summary>
public interface IVatService
{
    /// <summary>Lists the rates <see cref="Calculate"/> accepts.</summary>
    /// <returns>The rates in percent, ascending.</returns>
    VatRatesResponse ListRates();

    /// <summary>Applies a rate to a net amount.</summary>
    /// <param name="request">The amount and the rate.</param>
    /// <returns>The VAT and the gross amount.</returns>
    /// <exception cref="RequestRejectedException">The rate is not one of <see cref="ListRates"/>.</exception>
    VatCalculationResponse Calculate(VatCalculationRequest request);
}
