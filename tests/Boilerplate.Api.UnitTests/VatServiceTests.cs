namespace Boilerplate.Api.UnitTests;

public sealed class VatServiceTests
{
    private readonly VatService service = new();

    [Fact]
    public void ListRates_names_the_German_rates_ascending()
    {
        Assert.Equal([0m, 7m, 19m], this.service.ListRates().Rates);
    }

    [Theory]
    [InlineData("100.00", "19", "19.00", "119.00")]
    [InlineData("100.00", "7", "7.00", "107.00")]
    [InlineData("100.00", "0", "0.00", "100.00")]
    [InlineData("0", "19", "0", "0")]
    [InlineData("0.05", "19", "0.01", "0.06")] // 0.0095 rounds up
    [InlineData("0.02", "19", "0.00", "0.02")] // 0.0038 rounds down
    [InlineData("1000000000", "19", "190000000", "1190000000")]
    public void Calculate_applies_the_rate_and_rounds_commercially_to_cents(string net, string rate, string vat, string gross)
    {
        VatCalculationResponse result = this.service.Calculate(Request(decimal.Parse(net, CultureInfo.InvariantCulture), decimal.Parse(rate, CultureInfo.InvariantCulture)));

        Assert.Equal(decimal.Parse(net, CultureInfo.InvariantCulture), result.NetAmount);
        Assert.Equal(decimal.Parse(rate, CultureInfo.InvariantCulture), result.RatePercent);
        Assert.Equal(decimal.Parse(vat, CultureInfo.InvariantCulture), result.VatAmount);
        Assert.Equal(decimal.Parse(gross, CultureInfo.InvariantCulture), result.GrossAmount);
    }

    [Fact]
    public void A_rate_that_is_not_listed_is_rejected_on_its_member()
    {
        RequestRejectedException rejected = Assert.Throws<RequestRejectedException>(() => this.service.Calculate(Request(100m, 16m)));

        Assert.Equal("ratePercent", rejected.Member);
        Assert.Equal("The VAT rate must be one of 0, 7, 19.", rejected.Message);
    }

    [Fact]
    public void A_negative_amount_is_rejected()
    {
        RequestRejectedException rejected = Assert.Throws<RequestRejectedException>(() => this.service.Calculate(Request(-0.01m, 19m)));

        Assert.Equal("netAmount", rejected.Member);
    }

    [Fact]
    public void An_amount_with_more_than_two_decimals_is_rejected()
    {
        RequestRejectedException rejected = Assert.Throws<RequestRejectedException>(() => this.service.Calculate(Request(1.001m, 19m)));

        Assert.Equal("netAmount", rejected.Member);
    }

    [Fact]
    public void Missing_values_are_rejected_on_their_member()
    {
        Assert.Equal("netAmount", Assert.Throws<RequestRejectedException>(() => this.service.Calculate(new VatCalculationRequest { RatePercent = 19m })).Member);
        Assert.Equal("ratePercent", Assert.Throws<RequestRejectedException>(() => this.service.Calculate(new VatCalculationRequest { NetAmount = 1m })).Member);
    }

    [Fact]
    public void A_null_request_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => this.service.Calculate(null!));
    }

    private static VatCalculationRequest Request(decimal net, decimal rate) => new() { NetAmount = net, RatePercent = rate };
}
