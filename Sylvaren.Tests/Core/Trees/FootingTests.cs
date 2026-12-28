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
    public void ItStaysTheSameTreeAbove() => Assert.All(all, tree =>
        Assert.True(tree.Set.Logs.Where(log => log.Y > Footing.Highest + 2).ToHashSet().SetEquals(tree.Wood.Logs.Where(log => log.Y > Footing.Highest + 2))));

    [Fact]
    public void RootsClimbAndGoDown()
    {
        var giant = trees[^1].On(lands["slope"]);
        Assert.Contains(giant.Logs, log => log.Y < -1);
        Assert.Contains(giant.Logs, log => log.X > 8 && !trees[^1].Logs.Contains(log));
    }

    [Fact]
    public void FewRootsAreLostOnASlope() => Assert.All(all.Where(tree => tree.Land != "cliff"), tree =>
        Assert.True(tree.Set.Logs.Count >= tree.Wood.Logs.Count(log => log.Y >= 0) * 0.97));
}
