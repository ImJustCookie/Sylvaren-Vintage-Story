using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class DragTests
{
    const int M = Figure.Middle;

    static Drag Across(params int[] dots)
    {
        var drag = new Drag();
        foreach (var dot in dots) drag.Over(dot);
        return drag;
    }

    [Fact]
    public void DotsSnapInOnce() => Assert.Equal([0, 1, 2], Across(0, 0, 1, 1, 2).Dots);

    [Fact]
    public void GoingBackTakesTheLastDotOff() => Assert.Equal([0, 1], Across(0, 1, 2, 1).Dots);

    [Fact]
    public void SkippingADotOnTheRingGoesAlongIt() => Assert.Equal([0, 1, 2], Across(0, 2).Dots);

    [Fact]
    public void OppositeDotsGoThroughTheMiddle()
    {
        Assert.Equal([0, M, 3], Across(0, 3).Dots);
        Assert.Equal([0], Across(0, 3, 0).Dots);
    }

    [Fact]
    public void AStrokeIsNeverDrawnTwice()
    {
        Assert.Equal([0, 1, M, 0], Across(0, 1, M, 0).Dots);
        Assert.Equal([0, 1, M, 0], Across(0, 1, M, 0, 1).Dots);
        Assert.Equal([0, M, 1, 0], Across(0, M, 1, 0, 3).Dots);
    }

    [Fact]
    public void ADragDrawsItsStrokesOntoAFigure()
    {
        var figure = Across(1, 4, 5).Onto(default);
        Assert.True(figure.IsValid);
        Assert.Equal([(4, 5), (1, M), (4, M)], figure.StrokePairs());
    }
}
