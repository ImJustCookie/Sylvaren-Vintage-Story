using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class GapTests
{
    static (double X, double Z) OnBorder(int side, double along, double radius = Gap.RadiusOfBorder)
    {
        double angle = Gap.Centre(side) - Gap.Half + along * 2 * Gap.Half;
        return (Layout.Centre + Math.Cos(angle) * radius, Layout.Centre + Math.Sin(angle) * radius);
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(0, 1, 2)]
    [InlineData(-1, 0, 4)]
    [InlineData(0, -1, 6)]
    public void TheGapFacesWhoChoseTheSpell(double dx, double dz, int side) => Assert.Equal(side, Gap.Facing(dx, dz));

    [Fact]
    public void APointIsPlacedAlongTheGap()
    {
        var (x, z) = OnBorder(3, 0.25);
        Assert.Equal(0.25, Gap.ShareAlong(3, x, z, 1)!.Value, 3);
    }

    [Fact]
    public void ThePlacesAndTheMiddleAreNotOnTheGap()
    {
        Assert.Null(Gap.ShareAlong(0, Layout.Centre, Layout.Centre, ClosingStroke.Slack));
        var (x, z) = OnBorder(0, 0.5, Gap.RadiusOfBorder - 12);
        Assert.Null(Gap.ShareAlong(0, x, z, ClosingStroke.Slack));
    }

    [Fact]
    public void TheRestOfTheBorderIsNotTheGap()
    {
        var (x, z) = OnBorder(4, 0.5);
        Assert.Null(Gap.ShareAlong(0, x, z, ClosingStroke.Slack));
    }

    [Fact]
    public void TracingFromEndToEndClosesTheCircle()
    {
        var trace = new ClosingStroke(2);
        for (double along = 0; along <= 1; along += 0.1) trace.Add(OnBorder(2, along).X, OnBorder(2, along).Z);
        Assert.True(trace.Closed);
    }

    [Fact]
    public void TheOtherWayRoundClosesItToo()
    {
        var trace = new ClosingStroke(2);
        for (double along = 1; along >= 0; along -= 0.1) trace.Add(OnBorder(2, along).X, OnBorder(2, along).Z);
        Assert.True(trace.Closed);
    }

    [Fact]
    public void StoppingHalfwayLeavesItOpen()
    {
        var trace = new ClosingStroke(2);
        for (double along = 0; along <= 0.5; along += 0.1) trace.Add(OnBorder(2, along).X, OnBorder(2, along).Z);
        Assert.False(trace.Closed);
        Assert.False(trace.Broken);
    }

    [Fact]
    public void StartingInTheMiddleOfTheGapIsNotAStroke()
    {
        var trace = new ClosingStroke(2);
        trace.Add(OnBorder(2, 0.5).X, OnBorder(2, 0.5).Z);
        Assert.True(trace.Broken);
    }

    [Fact]
    public void LeavingTheBorderBreaksTheStroke()
    {
        var trace = new ClosingStroke(2);
        trace.Add(OnBorder(2, 0).X, OnBorder(2, 0).Z);
        trace.Add(Layout.Centre, Layout.Centre);
        for (double along = 0.1; along <= 1; along += 0.1) trace.Add(OnBorder(2, along).X, OnBorder(2, along).Z);
        Assert.False(trace.Closed);
    }

    [Fact]
    public void JumpingAcrossTheGapBreaksTheStroke()
    {
        var trace = new ClosingStroke(2);
        trace.Add(OnBorder(2, 0).X, OnBorder(2, 0).Z);
        trace.Add(OnBorder(2, 1).X, OnBorder(2, 1).Z);
        Assert.False(trace.Closed);
    }

    [Fact]
    public void AWobblyHandStillCloses()
    {
        var trace = new ClosingStroke(2);
        for (double along = 0; along <= 1; along += 0.1)
        {
            var (x, z) = OnBorder(2, along, Gap.RadiusOfBorder + (along * 10 % 2 < 1 ? 5 : -5));
            trace.Add(x, z);
        }
        Assert.True(trace.Closed);
    }
}
