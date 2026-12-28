using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class FootingTests
{
    static readonly Wood[] trees = [.. new[] { 1, 7, 28 }.SelectMany(seed => new[] { 10, 28, 54, 70 }.Select(height => new Wood(new Skeleton(seed), height)))];

    static readonly Dictionary<string, Func<int, int, int?>> lands = new()
    {
        ["slope"] = (x, _) => Math.Clamp((int)Math.Floor(x / 4.0), -Footing.Deepest, Footing.Highest),
        ["steps"] = (x, z) => x > 3 ? -3 : z > 3 ? 2 : 0,
        ["bumps"] = (x, z) => (x * 7 + z * 13) % 3 - 1,
        ["cliff"] = (x, _) => x > 5 ? null : 0,
        ["steep"] = (x, _) => Math.Clamp((int)Math.Floor(x * 0.9), -Footing.Deepest, Footing.Highest),
        ["mound"] = (x, z) => Math.Max(-Footing.Deepest, -(int)(Math.Max(0, Math.Sqrt(x * x + z * z) - 2) * 1.1)),
    };

    static readonly (string Land, Wood Wood, Wood Set)[] all = [.. lands.SelectMany(land => trees.Select(wood => (land.Key, wood, wood.On(land.Value))))];

    static IEnumerable<(int X, int Y, int Z)> Lowest(Wood wood) => wood.Logs.GroupBy(log => (log.X, log.Z)).Select(column => column.MinBy(log => log.Y));

    [Fact]
    public void OnFlatGroundNothingChanges() => Assert.All(trees, wood => Assert.True(wood.On((_, _) => 0).Logs.SetEquals(wood.Logs.Where(log => log.Y >= 0))));

    [Fact]
    public void WhatStoodOnTheGroundStillDoes() => Assert.All(all, tree =>
    {
        var ground = lands[tree.Land];
        Assert.All(Lowest(tree.Set).Where(log => log.Y <= 0 && ground(log.X, log.Z) != null), log => Assert.True(log.Y <= ground(log.X, log.Z)));
    });

    [Fact]
    public void AllOfItHoldsTogether() => Assert.All(all, tree =>
    {
        var held = new HashSet<(int X, int Y, int Z)> { (0, 0, 0) };
        var next = new Queue<(int X, int Y, int Z)>(held);
        while (next.TryDequeue(out var log))
            foreach (var near in Cell.Around(log))
                if (tree.Set.Logs.Contains(near) && held.Add(near)) next.Enqueue(near);
        Assert.Equal(tree.Set.Logs.Count, held.Count);
    });

    [Fact]
    public void ACliffBesideItDoesNotCutIt() => Assert.All(Enumerable.Range(10, 9), seed =>
    {
        var tree = new Wood(new Skeleton(seed), 18);
        Assert.All(Cell.Sides.Where(side => side.Y == 0), side =>
        {
            bool IsRock(int x, int z) => x * side.X + z * side.Z >= 1;
            var wood = tree.On((x, z) => IsRock(x, z) ? Footing.Highest : 0);
            Assert.False(new Room(wood, new Leaves(wood), at => at.Y < (IsRock(at.X, at.Z) ? 20 : 0) ? Site.Natural : Site.Free).IsTight);
        });
    });

    [Fact]
    public void ItStaysTheSameTreeAbove() => Assert.All(all, tree =>
        Assert.True(tree.Set.Logs.Where(log => log.Y > Footing.Highest + 2).ToHashSet().SetEquals(tree.Wood.Logs.Where(log => log.Y > Footing.Highest + 2))));

    [Fact]
    public void ItsHeartIsOnTheTrunkAndInReach() => Assert.All(all, tree =>
    {
        var ground = lands[tree.Land];
        var places = HeartPlace.Find(tree.Set, new Leaves(tree.Set));
        Assert.Contains(places, place => place.Width >= (tree.Wood.Height < 28 ? 1 : tree.Wood.Height < 54 ? 2 : tree.Wood.Height < 70 ? 3 : 4));
        Assert.All(places, place =>
        {
            Assert.All(place.Blocks, at => Assert.Contains(at, tree.Set.Trunk));
            Assert.All(place.Blocks, at => Assert.True(at.Y > (ground(at.X + place.Side.X, at.Z + place.Side.Z) ?? at.Y - 1)));
            Assert.True(place.Lowest - ground(place.At.X + 2 * place.Side.X, place.At.Z + 2 * place.Side.Z) <= HeartPlace.ReachAt(tree.Set.Height));
        });
    });

    [Fact]
    public void ItKeepsShortRoots() => Assert.All(all.Where(tree => tree.Wood.Roots.Count > 0), tree =>
    {
        var foot = tree.Wood.Trunk.Where(log => log.Y == 0).ToList();
        var roots = tree.Set.Logs.Except(tree.Set.Trunk).ToList();
        Assert.NotEmpty(roots);
        Assert.All(roots, root => Assert.True(foot.Min(log => Math.Abs(log.X - root.X) + Math.Abs(log.Z - root.Z)) <= 1 + tree.Wood.Height / 6));
    });

    [Fact]
    public void RootsGoDownWithTheGround()
    {
        var giant = trees[^1].On(lands["mound"]);
        Assert.Contains(giant.Logs.Except(giant.Trunk), log => log.Y < -3);
    }
}
