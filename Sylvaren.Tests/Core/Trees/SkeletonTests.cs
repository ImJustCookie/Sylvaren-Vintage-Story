using System.Numerics;
using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class SkeletonTests
{
    static readonly Skeleton[] trees = [.. Enumerable.Range(1, 40).Select(seed => new Skeleton(seed))];

    [Fact]
    public void OneSeedIsAlwaysTheSameTree()
    {
        var again = new Skeleton(7);
        Assert.Equal(trees[6].Joints, again.Joints);
        Assert.Equal(trees[6].Twigs, again.Twigs);
        Assert.Equal(trees[6].RootPaths, again.RootPaths);
    }

    [Fact]
    public void EveryTreeIsDifferent() => Assert.Equal(trees.Length, trees.Select(tree => tree.Fork).Distinct().Count());

    [Fact]
    public void EveryJointHoldsToTheFoot() => Assert.All(trees, tree =>
    {
        Assert.Equal(Vector3.Zero, tree.Joints[0].At);
        Assert.Equal(-1, tree.Joints[0].Parent);
        for (int i = 1; i < tree.Joints.Count; i++) Assert.InRange(tree.Joints[i].Parent, 0, i - 1);
    });

    [Fact]
    public void NoBranchHasAHole() => Assert.All(trees, tree =>
        Assert.All(tree.Joints.Skip(1), joint => Assert.InRange(Vector3.Distance(joint.At, tree.Joints[joint.Parent].At), 0, 0.06f)));

    [Fact]
    public void TwigsEndTheBranches() => Assert.All(trees, tree =>
    {
        var bearing = tree.Joints.Select(joint => joint.Parent).ToHashSet();
        Assert.Equal(Crown.TwigCount, tree.Twigs.Select(twig => twig.Last).Distinct().Count());
        Assert.All(tree.Twigs, twig => Assert.True(twig.First <= twig.Last && !bearing.Contains(twig.Last)));
    });

    [Fact]
    public void TheCrownSitsOverTheFoot() => Assert.All(trees, tree =>
    {
        var tips = tree.Twigs.Select(twig => tree.Joints[twig.Last].At).ToList();
        Assert.InRange(new Vector2(tips.Average(tip => tip.X), tips.Average(tip => tip.Z)).Length(), 0, 0.15f);
    });

    [Fact]
    public void TheTrunkStaysOverTheFoot() => Assert.All(trees, tree =>
    {
        Assert.InRange(tree.Fork.Y, 0.24f, 0.32f);
        Assert.InRange(new Vector2(tree.Fork.X, tree.Fork.Z).Length(), 0, 0.2f);
    });

    [Fact]
    public void RootsRunOutAndGoUnderground() => Assert.All(trees, tree =>
    {
        Assert.InRange(tree.RootPaths.Count, 6, 8);
        Assert.All(tree.RootPaths, path => Assert.True(path[0].Y > 0 && path[^1].Y < 0));
    });
}
