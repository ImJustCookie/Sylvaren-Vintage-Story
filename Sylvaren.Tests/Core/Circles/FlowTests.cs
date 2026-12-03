using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class FlowTests
{
    static readonly Figure rune = default(Figure).With(0, 1);

    static Circle Written(params int[] places)
    {
        var circle = new Circle();
        foreach (int place in places) circle.SetFigure(place, rune);
        return circle;
    }

    [Fact]
    public void EnergyStartsAtTheHeartAndSpreads()
    {
        var circle = Written(Layout.Heart, 1, 2, 5);
        circle.AddLine(1, 2);
        circle.AddLine(Layout.Heart, 1);
        circle.AddLine(Layout.Heart, 5);
        var flow = Flow.From(circle);
        Assert.Equal([0, 0, 1], flow.Select(f => f.Depth));
        Assert.Equal((1, 2), flow[^1].Line);
        Assert.Equal(1, Flow.Deepest(flow));
    }

    [Fact]
    public void WithoutAHeartItStartsAtTheFirstRune()
    {
        var circle = Written(3, 4);
        circle.AddLine(3, 4);
        Assert.Equal([0], Flow.From(circle).Select(f => f.Depth));
    }

    [Fact]
    public void LinesItCannotReachStayDark()
    {
        var circle = Written(Layout.Heart, 1, 4, 5);
        circle.AddLine(Layout.Heart, 1);
        circle.AddLine(4, 5);
        Assert.Equal([(0, 1)], Flow.From(circle).Select(f => f.Line));
    }

    [Fact]
    public void ABlankCircleHasNoFlow() => Assert.Empty(Flow.From(new Circle()));
}
