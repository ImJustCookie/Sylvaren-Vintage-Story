using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class WoodTests
{
    static readonly int[] heights = [10, 18, 28, 40, 54, 70];
    static readonly Wood[][] trees = [.. Enumerable.Range(1, 20).Select(seed => new Skeleton(seed)).Select(tree => heights.Select(height => new Wood(tree, height)).ToArray())];

    static IEnumerable<Wood> All => trees.SelectMany(ages => ages);

    [Fact]
    public void AllTheWoodHoldsToTheFoot() => Assert.All(All, wood =>
    {
        Assert.Equal(wood.Logs.Count, Held(wood.Logs));
        Assert.Equal(wood.Logs.Count + wood.Twigs.Count, Held(wood.Logs.Union(wood.Twigs).ToHashSet()));
    });

    [Fact]
    public void ABlockIsALogOrATwig() => Assert.All(All, wood => Assert.False(wood.Logs.Overlaps(wood.Twigs)));

    [Fact]
    public void ATreeKeepsGrowing() => Assert.All(trees, ages =>
    {
        for (int i = 1; i < ages.Length; i++)
        {
            Assert.True(ages[i].Logs.Count > ages[i - 1].Logs.Count);
            Assert.True(Top(ages[i]) > Top(ages[i - 1]));
        }
    });

    [Fact]
    public void ATreeStaysUnderItsHeight() => Assert.All(trees, ages =>
    {
        for (int i = 0; i < ages.Length; i++) Assert.InRange(Top(ages[i]), heights[i] * 0.7f, heights[i]);
    });

    [Fact]
    public void AnOldTrunkHasAFlatPlace() => Assert.All(trees.SelectMany(ages => ages[^2..]), wood =>
        Assert.Contains(wood.Logs, log => log.Y is >= 2 and <= 6 && Cell.Sides.Any(side => side.Y == 0 && IsFlat(wood, log, side))));

    static bool IsFlat(Wood wood, (int X, int Y, int Z) middle, (int X, int Y, int Z) side) =>
        Enumerable.Range(0, 9).Select(i => (X: middle.X + side.Z * (i % 3 - 1), Y: middle.Y + i / 3 - 1, Z: middle.Z - side.X * (i % 3 - 1)))
            .All(at => wood.Logs.Contains(at) && !wood.Logs.Contains(Cell.Beside(at, side)));

    static int Top(Wood wood) => wood.Logs.Concat(wood.Twigs).Max(block => block.Y);

    static int Held(IReadOnlySet<(int, int, int)> wood)
    {
        var held = new HashSet<(int, int, int)> { (0, 0, 0) };
        var next = new Queue<(int X, int Y, int Z)>(held);
        while (next.TryDequeue(out var b))
            foreach (var near in new[] { (b.X + 1, b.Y, b.Z), (b.X - 1, b.Y, b.Z), (b.X, b.Y + 1, b.Z), (b.X, b.Y - 1, b.Z), (b.X, b.Y, b.Z + 1), (b.X, b.Y, b.Z - 1) })
                if (wood.Contains(near) && held.Add(near)) next.Enqueue(near);
        return held.Count;
    }
}
