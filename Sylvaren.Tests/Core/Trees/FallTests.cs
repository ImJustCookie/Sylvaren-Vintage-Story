using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class FallTests
{
    static readonly Wood wood = new(new Skeleton(28), 40);
    static readonly Leaves leaves = new(wood);

    static (IReadOnlyList<(int X, int Y, int Z)> Logs, IReadOnlyList<(int X, int Y, int Z)> Leaves) After(Func<(int X, int Y, int Z), bool> isCut, Func<(int X, int Y, int Z), bool>? wasGone = null)
    {
        var there = wood.Logs.Where(log => wasGone?.Invoke(log) != true).ToHashSet();
        var cut = there.Where(isCut).ToHashSet();
        var logs = Fall.Logs(cut, log => there.Contains(log) && !cut.Contains(log), at => at.Y < 0);
        return (logs, Fall.Leaves(wood, leaves, cut.Concat(logs).ToHashSet()));
    }

    [Fact]
    public void ACutTrunkBringsDownAllAbove()
    {
        var fall = After(log => log.Y == 6);
        Assert.True(wood.Logs.Where(log => log.Y > 6).ToHashSet().SetEquals(fall.Logs));
        Assert.Equal(wood.Twigs.Count + leaves.Blocks.Count, fall.Leaves.Count);
    }

    [Fact]
    public void ANotchBringsDownNothing()
    {
        var bark = wood.Logs.First(log => log.Y == 3);
        Assert.Empty(After(log => log == bark).Logs);
    }

    [Fact]
    public void ACutLimbLeavesTheRest()
    {
        var fall = After(log => log.X == 6 && log.Y > 8);
        Assert.NotEmpty(fall.Logs);
        Assert.All(fall.Logs, log => Assert.True(log.X > 6));
        Assert.NotEmpty(fall.Leaves);
        Assert.True(fall.Leaves.Count < leaves.Blocks.Count / 2);
    }

    [Fact]
    public void APieceLeftHangingBeforeStays()
    {
        var fall = After(log => log.Z == 6 && log.Y > 8, log => log.X == 6 && log.Y > 8);
        Assert.NotEmpty(fall.Logs);
        Assert.All(fall.Logs, log => Assert.True(log.Z > 6));
        Assert.Contains(wood.Logs, log => log.X > 6 && log.Z < 6 && log.Y > 8);
    }

    // low is not enough, it has to stand on something
    [Fact]
    public void ALowPieceOverNothingFalls()
    {
        HashSet<(int X, int Y, int Z)> beam = [(0, 0, 0), (1, 0, 0), (2, 0, 0)];
        Assert.Equal([(2, 0, 0)], Fall.Logs(new HashSet<(int X, int Y, int Z)> { (1, 0, 0) }, log => log != (1, 0, 0) && beam.Contains(log), at => at == (0, -1, 0)));
    }

    [Fact]
    public void ItFallsFromTheTop() => Assert.Equal(After(log => log.Y == 6).Logs.Max(log => log.Y), After(log => log.Y == 6).Logs[0].Y);
}
