namespace Boilerplate.Api.UnitTests;

public sealed class AccessControllerTests
{
    [Fact]
    public void Get_hands_the_access_of_the_request_to_the_service()
    {
        PlatformAccess access = new(Guid.NewGuid(), "boilerplate-api", null, null, null, new HashSet<string>(StringComparer.Ordinal));
        DefaultHttpContext http = new();
        http.Features.Set(access);
        AccessResponse answer = new(true, access.TenantId, "boilerplate-api", null, null, null, []);
        IAccessService service = Substitute.For<IAccessService>();
        service.Describe(access).Returns(answer);
        AccessController controller = new(service) { ControllerContext = new ControllerContext { HttpContext = http } };

        Assert.Same(answer, controller.Get().Value);
    }

    [Fact]
    public void The_controller_needs_a_service()
    {
        Assert.Throws<ArgumentNullException>(() => new AccessController(null!));
    }
}
