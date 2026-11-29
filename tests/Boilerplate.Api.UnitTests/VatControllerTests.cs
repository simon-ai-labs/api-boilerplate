namespace Boilerplate.Api.UnitTests;

public sealed class VatControllerTests
{
    private readonly IVatService service = Substitute.For<IVatService>();

    [Fact]
    public void ListRates_returns_what_the_service_lists()
    {
        VatRatesResponse rates = new([19m]);
        this.service.ListRates().Returns(rates);

        Assert.Same(rates, new VatController(this.service).ListRates().Value);
    }

    [Fact]
    public void Calculate_hands_the_request_to_the_service_and_returns_its_answer()
    {
        VatCalculationRequest request = new() { NetAmount = 1m, RatePercent = 19m };
        VatCalculationResponse answer = new(1m, 19m, 0.19m, 1.19m);
        this.service.Calculate(request).Returns(answer);

        Assert.Same(answer, new VatController(this.service).Calculate(request).Value);
    }

    [Fact]
    public void A_service_failure_propagates_unchanged_to_the_central_boundary()
    {
        RequestRejectedException failure = new("ratePercent", "no");
        this.service.Calculate(Arg.Any<VatCalculationRequest>()).Returns(_ => throw failure);

        Assert.Same(failure, Assert.Throws<RequestRejectedException>(() => new VatController(this.service).Calculate(new VatCalculationRequest())));
    }

    [Fact]
    public void The_controller_needs_a_service()
    {
        Assert.Throws<ArgumentNullException>(() => new VatController(null!));
    }
}
