namespace Boilerplate.Api.UnitTests;

public sealed class BoilerplateMcpToolsTests
{
    private readonly IVatService service = Substitute.For<IVatService>();

    [Fact]
    public void ListRates_returns_what_the_service_lists()
    {
        VatRatesResponse rates = new([7m]);
        this.service.ListRates().Returns(rates);

        Assert.Same(rates, BoilerplateMcpTools.ListRates(this.service));
    }

    [Fact]
    public void Calculate_builds_the_same_request_the_REST_route_binds()
    {
        VatCalculationResponse answer = new(10m, 7m, 0.7m, 10.7m);
        this.service.Calculate(Arg.Is<VatCalculationRequest>(r => r.NetAmount == 10m && r.RatePercent == 7m)).Returns(answer);

        Assert.Same(answer, BoilerplateMcpTools.Calculate(10m, 7m, this.service));
    }

    [Fact]
    public void Both_tools_need_a_service()
    {
        Assert.Throws<ArgumentNullException>(() => BoilerplateMcpTools.ListRates(null!));
        Assert.Throws<ArgumentNullException>(() => BoilerplateMcpTools.Calculate(1m, 19m, null!));
    }
}
