using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class SheddingTests
{
    static readonly (int Height, Wood Wood, Leaves Leaves, IReadOnlyList<((int X, int Y, int Z) At, float When, bool IsGone)> Steps)[] trees = [.. new[] { 10, 28, 54 }.Select(height =>
    {
        var wood = new Wood(new Skeleton(3), height);
        var leaves = new Leaves(wood);
        return (height, wood, leaves, Shedding.Of(wood, leaves, 3, height));
    })];

    [Fact]
    public void EveryLeafThinsThenGoes() => Assert.All(trees, tree =>
    {
        var crown = tree.Leaves.Blocks.Concat(tree.Wood.Twigs).ToHashSet();
        Assert.Equal(crown, tree.Steps.Select(step => step.At).ToHashSet());
        Assert.All(tree.Steps.GroupBy(step => step.At), leaf => Assert.Equal([false, true], leaf.Select(step => step.IsGone)));
        Assert.InRange(tree.Steps[^1].When, 0, Math.Max(Shedding.Seconds(tree.Height), 1.3f * DeathWave.Seconds(tree.Height) + 1));
    });

    [Fact]
    public void ItNeverGoesFloorByFloor() => Assert.All(trees, tree =>
    {
        var gone = tree.Steps.Where(step => step.IsGone).ToList();
        var ups = gone.Take(gone.Count / 3).Select(step => step.At.Y).ToList();
        double low = gone.Min(step => step.At.Y), high = gone.Max(step => step.At.Y), all = gone.Average(step => step.At.Y);
        Assert.InRange(ups.Average(), all - 0.12 * (high - low), all + 0.12 * (high - low));
        Assert.True(ups.Max() - ups.Min() > 0.8 * (high - low));
    });

    [Fact]
    public void TheWaveComesFirst() => Assert.All(trees, tree => Assert.All(tree.Steps, step =>
        Assert.True(step.When >= DeathWave.When(MathF.Sqrt(step.At.X * step.At.X + step.At.Z * step.At.Z) / DeathWave.Reach(tree.Height), tree.Height))));

    [Fact]
    public void TheTwigsHoldLongest() => Assert.All(trees, tree =>
        Assert.True(tree.Steps.Where(step => tree.Wood.Twigs.Contains(step.At)).Average(step => step.When) > tree.Steps.Where(step => !tree.Wood.Twigs.Contains(step.At)).Average(step => step.When)));
}
