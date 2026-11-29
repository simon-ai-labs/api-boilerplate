namespace Boilerplate.Api.Dtos;

/// <summary>The result of a VAT calculation, rounded commercially to cents.</summary>
/// <param name="NetAmount">The net amount in EUR.</param>
/// <param name="RatePercent">The applied rate in percent.</param>
/// <param name="VatAmount">The VAT in EUR.</param>
/// <param name="GrossAmount">Net amount plus VAT in EUR.</param>
public sealed record VatCalculationResponse(
    decimal NetAmount,
    decimal RatePercent,
    decimal VatAmount,
    decimal GrossAmount);
