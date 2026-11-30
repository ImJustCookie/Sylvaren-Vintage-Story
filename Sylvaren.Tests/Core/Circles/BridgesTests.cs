using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class BridgesTests
{
    const int H = Layout.Heart;

    static List<BridgeFault> Check(Dictionary<int, int> notches, params (int, int)[] lines) => Bridges.Faults(notches, lines);

    [Fact]
    public void ATriangleOfTwoNotchRunesHolds() =>
        Assert.Empty(Check(new() { [H] = 2, [1] = 2, [3] = 2 }, (H, 1), (1, 3), (3, H)));

    [Fact]
    public void AHeartWithTwoOneNotchRunesHolds() =>
        Assert.Empty(Check(new() { [H] = 2, [1] = 1, [5] = 1 }, (H, 1), (H, 5)));

    [Fact]
    public void EveryNotchNeedsItsLine()
    {
        Assert.Contains(BridgeFault.WrongCount, Check(new() { [H] = 2, [1] = 1 }, (H, 1)));
        Assert.Contains(BridgeFault.WrongCount, Check(new() { [H] = 1, [1] = 1, [2] = 1 }, (H, 1), (H, 2)));
    }

    [Fact]
    public void LinesMayNotCross() =>
        Assert.Contains(BridgeFault.Crossing, Check(new() { [1] = 1, [5] = 1, [3] = 1, [7] = 1 }, (1, 5), (3, 7)));

    [Fact]
    public void LinesMayNotGoThroughARune() =>
        Assert.Contains(BridgeFault.Through, Check(new() { [H] = 2, [1] = 1, [5] = 1 }, (1, 5)));

    [Fact]
    public void LinesEndOnRunes() =>
        Assert.Contains(BridgeFault.ToNothing, Check(new() { [H] = 1 }, (H, 4)));

    [Fact]
    public void TheRunesMakeOneFigure() =>
        Assert.Contains(BridgeFault.Apart, Check(new() { [1] = 1, [2] = 1, [5] = 1, [6] = 1 }, (1, 2), (5, 6)));

    [Fact]
    public void NeighboursOnTheRingCanBeJoined() =>
        Assert.Empty(Check(new() { [1] = 1, [2] = 2, [3] = 1 }, (1, 2), (2, 3)));

    [Fact]
    public void ALineBetweenTwoPlacesBrushesTheOneBetweenThem() =>
        Assert.Contains(BridgeFault.Through, Check(new() { [1] = 2, [2] = 2, [3] = 2 }, (1, 2), (2, 3), (3, 1)));
}
