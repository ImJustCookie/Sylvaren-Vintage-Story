using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class FallTests
{
    static readonly Wood wood = new(new Skeleton(28), 40);
    static readonly Leaves leaves = new(wood);

    static Fall After(Func<(int X, int Y, int Z), bool> isCut, Func<(int X, int Y, int Z), bool>? wasGone = null)
    {
        var there = wood.Logs.Where(log => wasGone?.Invoke(log) != true).ToHashSet();
        var cut = there.Where(isCut).ToHashSet();
        return new(wood, leaves, there.Except(cut).ToHashSet(), cut);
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
        var fall = After(log => log == bark);
        Assert.Empty(fall.Logs);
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

    [Fact]
    public void ItFallsFromTheTop() => Assert.Equal(After(log => log.Y == 6).Logs.Max(log => log.Y), After(log => log.Y == 6).Logs[0].Y);
}
