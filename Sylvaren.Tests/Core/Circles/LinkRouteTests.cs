using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class LinkRouteTests
{
    [Fact]
    public void ALinkBendsAroundRunesItDoesNotJoin()
    {
        (double X, double Y) a = (0, 0), b = (100, 0), centre = (50, 200);
        var control = LinkRoute.Control(a, b, centre, [(50, 0, 40)]);
        for (int i = 1; i < 24; i++)
            Assert.True(Geometry.Distance(LinkRoute.PointOn(a, control, b, i / 24.0), (50, 0)) >= 40);
    }

    [Fact]
    public void WithNothingInTheWayALinkIsStraight() =>
        Assert.Equal((50.0, 0.0), LinkRoute.Control((0, 0), (100, 0), (50, 200), []));
}
