using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class BridgesTests
{
    const int H = Layout.Heart;

    static Circle Draw(params (int Place, int[] Toward)[] runes)
    {
        var circle = new Circle();
        foreach (var (place, toward) in runes)
        {
            var figure = default(Figure).WithMark(Figure.Middle, Mark.Ring);
            foreach (int other in toward) figure = figure.WithMark(Bridges.MarkTowards(place, other), Mark.Dot);
            circle.SetFigure(place, figure);
        }
        return circle;
    }

    static Circle Join(Circle circle, params (int A, int B)[] lines)
    {
        foreach (var (a, b) in lines) circle.AddLine(a, b);
        return circle;
    }

    [Fact]
    public void RunesFaceAwayFromTheHeart()
    {
        Assert.Equal(0, Bridges.MarkTowards(H, 1));
        Assert.Equal(3, Bridges.MarkTowards(1, H));
        Assert.Equal(3, Bridges.MarkTowards(3, H));
        Assert.Equal(2, Bridges.MarkTowards(1, 2));
    }

    [Fact]
    public void EastAndWestOfTheHeartFallBetweenTwoMarks()
    {
        Assert.Equal(2, Bridges.MarkTowards(H, 3));
        Assert.Equal(5, Bridges.MarkTowards(H, 7));
    }

    [Fact]
    public void AHeartJoinedMarkToMarkHolds() =>
        Assert.Empty(Bridges.Faults(Join(Draw((H, [1, 5]), (1, [H]), (5, [H])), (H, 1), (H, 5))));

    [Fact]
    public void ABlankCircleHolds() => Assert.Empty(Bridges.Faults(new Circle()));

    [Fact]
    public void ALineLeavesThroughMarksFacingEachOther()
    {
        var circle = Draw((H, [1]), (1, [H]), (5, []));
        Assert.True(Bridges.CanDraw(circle, H, 1));
        Assert.False(Bridges.CanDraw(circle, H, 5));
    }

    [Fact]
    public void ALineNeedsARuneAtBothEnds() => Assert.False(Bridges.CanDraw(Draw((H, [4])), H, 4));

    [Fact]
    public void AMarkCarriesOneLine()
    {
        var circle = Join(Draw((H, [1]), (1, [H]), (4, [1])), (1, H));
        circle.SetSize(1, 3);
        circle.SetSize(4, 3);
        Assert.False(Bridges.CanDraw(circle, 1, 4));
    }

    [Fact]
    public void SmallRunesOnlyReachTheirNeighbours()
    {
        var circle = Draw((1, [3]), (3, [1]));
        Assert.False(Bridges.CanDraw(circle, 1, 3));
        circle.SetSize(1, 2);
        circle.SetSize(3, 2);
        Assert.True(Bridges.CanDraw(circle, 1, 3));
    }

    [Fact]
    public void ABigRuneBlocksTheLinePassingIt()
    {
        var circle = Draw((8, [2]), (2, [8]), (1, []));
        circle.SetSize(8, 2);
        circle.SetSize(2, 2);
        Assert.True(Bridges.CanDraw(circle, 8, 2));
        circle.SetSize(1, 2);
        Assert.False(Bridges.CanDraw(circle, 8, 2));
    }

    [Fact]
    public void LinesNeverCross()
    {
        var circle = Join(Draw((8, [4]), (4, [8]), (2, [6]), (6, [2])), (8, 4));
        foreach (int place in new[] { 8, 4, 2, 6 }) circle.SetSize(place, 3);
        Assert.False(Bridges.CanDraw(circle, 2, 6));
    }

    [Fact]
    public void ShrinkingARuneCanBreakItsLine()
    {
        var circle = Join(Draw((1, [3]), (3, [1])), (1, 3));
        circle.SetSize(1, 2);
        circle.SetSize(3, 2);
        Assert.True(Bridges.Stands(circle, 1, 3));
        circle.SetSize(3, 1);
        Assert.False(Bridges.Stands(circle, 1, 3));
    }

    [Fact]
    public void BrokenLinesAreWipedAway()
    {
        var circle = Join(Draw((H, [1, 5]), (1, [H]), (5, [H])), (H, 1), (H, 5));
        circle.SetFigure(5, default);
        Assert.Equal(1, Bridges.Prune(circle));
        Assert.Equal([(H, 1)], circle.Lines);
    }

    [Fact]
    public void EveryMarkNeedsItsLine() =>
        Assert.Equal([BridgeFault.OpenMark], Bridges.Faults(Join(Draw((H, [1, 5]), (1, [H])), (H, 1))));

    [Fact]
    public void TheMiddleMarkIsNoExit() =>
        Assert.Empty(Bridges.Faults(Join(Draw((H, [1]), (1, [H])), (H, 1))));

    [Fact]
    public void EveryRuneIsJoined() =>
        Assert.Equal([BridgeFault.Apart], Bridges.Faults(Join(Draw((1, [2]), (2, [1]), (5, [6]), (6, [5])), (1, 2), (5, 6))));
}
