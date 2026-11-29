namespace Boilerplate.Api.Dtos;

/// <summary>The VAT rates a calculation accepts.</summary>
/// <param name="Rates">The rates in percent, ascending.</param>
public sealed record VatRatesResponse(IReadOnlyList<decimal> Rates);
