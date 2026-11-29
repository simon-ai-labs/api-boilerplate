namespace Boilerplate.Api.Dtos;

/// <summary>A net amount and the VAT rate to apply to it.</summary>
public sealed record VatCalculationRequest
{
    /// <summary>The net amount in EUR, at most two decimal places.</summary>
    /// <example>100.00</example>
    [Required]
    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true)]
    public decimal? NetAmount { get; init; }

    /// <summary>The VAT rate in percent. One of the rates <c>GET /v1/vat/rates</c> lists.</summary>
    /// <example>19</example>
    [Required]
    public decimal? RatePercent { get; init; }
}
