using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class RoomTests
{
    static readonly (Wood Wood, Leaves Leaves)[] trees = [.. new[] { 1, 28 }.SelectMany(seed => new[] { 10, 18, 28, 40, 54, 70 }.Select(height => Grow(seed, height)))];

    static (Wood, Leaves) Grow(int seed, int height)
    {
        var wood = new Wood(new Skeleton(seed), height);
        return (wood, new Leaves(wood));
    }

    static Site Meadow(Spot at) => at.Y < 0 ? Site.Natural : Site.Free;

    static Room In((Wood Wood, Leaves Leaves) tree, Func<Spot, bool> isBuilt) =>
        new(tree.Wood, tree.Leaves, at => isBuilt(at) ? Site.Built : Meadow(at));

    static IEnumerable<Spot> Blocks(Room room) => room.Wood.Logs.Concat(room.Wood.Twigs).Concat(room.Leaves.Blocks);

    // a hut of 7 by 7 with walls of 4 and a flat roof
    static Func<Spot, bool> Hut(int x, int z) => at =>
        Math.Abs(at.X - x) <= 3 && Math.Abs(at.Z - z) <= 3 && (at.Y == 4 || at.Y is >= 0 and < 4 && (Math.Abs(at.X - x) == 3 || Math.Abs(at.Z - z) == 3));

    [Fact]
    public void AWholeTreeStandsInAMeadow() => Assert.All(trees, tree =>
    {
        var room = In(tree, _ => false);
        Assert.False(room.IsTight);
        Assert.True(room.Wood.Logs.SetEquals(tree.Wood.Logs));
        Assert.True(room.Wood.Twigs.SetEquals(tree.Wood.Twigs));
        Assert.True(room.Leaves.Blocks.SetEquals(tree.Leaves.Blocks));
        Assert.Equal(tree.Wood.Heart, room.Heart);
    });

    [Fact]
    public void ALadderAndALanternDoNotStopIt() => Assert.All(new[] { 1, 28, 36, 101 }, seed =>
    {
        var small = new Wood(new Skeleton(seed), 18).Logs;
        int edge = small.Where(log => log.Y == 2 && log.Z == 0 && log.X < 5).Max(log => log.X) + 1;
        bool IsHung(Spot at) => !small.Contains(at) && at.X == edge && (at.Z == 0 && at.Y is >= 0 and < 5 || at == (edge, 3, 1));
        var tree = Grow(seed, 28);
        var room = new Room(tree.Item1, tree.Item2, at => IsHung(at) ? Site.Hung : Meadow(at));
        Assert.False(room.IsTight);
        Assert.DoesNotContain(Blocks(room), IsHung);
    });

    [Fact]
    public void NothingTouchesAHut() => Assert.All(trees, tree =>
    {
        var hut = Hut(9, 0);
        var room = In(tree, hut);
        Assert.DoesNotContain(Blocks(room), at => hut(at));
        Assert.DoesNotContain(Blocks(room), at => at.Y is >= 0 and < 4 && Math.Abs(at.X - 9) < 3 && Math.Abs(at.Z) < 3);
        Assert.DoesNotContain(room.Wood.Logs, at => hut((at.X, at.Y - 1, at.Z)) || hut((at.X, at.Y - 2, at.Z)));
        Assert.DoesNotContain(room.Leaves.Blocks, at => Cell.Around(at).Any(hut));
    });

    [Fact]
    public void ABranchDoesNotGoOnBehindAWall() => Assert.All(trees, tree =>
        Assert.DoesNotContain(Blocks(In(tree, at => at.X == 6 && at.Y >= -5)), at => at.X >= 6));

    [Fact]
    public void WhatStandsHoldsToTheFoot() => Assert.All(trees, tree =>
    {
        var blocks = Blocks(In(tree, Hut(9, 0))).ToHashSet();
        Assert.Equal(blocks.Count, Cell.Reached([(0, 0, 0)], blocks.Contains).Count);
    });

    [Fact]
    public void AHutUnderAGiantIsNoTrouble() => Assert.False(In(trees[^1], Hut(20, 0)).IsTight);

    [Fact]
    public void AHouseAgainstTheTrunkIs() => Assert.All(trees, tree => Assert.True(In(tree, at => at.X >= 0 && at.Y is >= 0 and < 6).IsTight));

    [Fact]
    public void ALowRoofIsTooLow() => Assert.All(trees, tree => Assert.True(In(tree, at => at.Y == 5).IsTight));

    [Fact]
    public void TheHeartKeepsAwayFromAHillside() => Assert.All(trees, tree =>
    {
        var best = tree.Wood.Heart!;
        Site Hill(Spot at) => best.Blocks.Any(part => Cell.Beside(part, best.Side) == at) ? Site.Natural : Meadow(at);
        var room = new Room(tree.Wood, tree.Leaves, Hill);
        Assert.NotNull(room.Heart);
        Assert.All(room.Heart.Blocks, part => Assert.Equal(Site.Free, Hill(Cell.Beside(part, room.Heart.Side))));
    });
}
