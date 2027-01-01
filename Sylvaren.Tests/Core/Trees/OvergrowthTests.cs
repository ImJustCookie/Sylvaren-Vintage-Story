using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class OvergrowthTests
{
    const int Kinds = 7;

    static Overgrowth Around(int seed, int height) => new(seed, height, Grove.Reach(height));

    static IEnumerable<(int X, int Z)> Within(double blocks) =>
        from x in Enumerable.Range(-60, 121) from z in Enumerable.Range(-60, 121) where x * x + z * z <= blocks * blocks select (x, z);

    static double Share(int height, double from, double to, Func<Overgrowth, int, int, bool> has) => Enumerable.Range(1, 10).Average(seed =>
    {
        var garden = Around(seed, height);
        return Within(to).Where(at => at.X * at.X + at.Z * at.Z >= from * from).Average(at => has(garden, at.X, at.Z) ? 1 : 0);
    });

    [Theory]
    [InlineData(10)]
    [InlineData(28)]
    [InlineData(54)]
    public void TheLandIsRicherTowardsTheTree(int height)
    {
        double near = Share(height, 0, height * 0.25, (garden, x, z) => garden.IsGrown(x, z));
        double edge = Share(height, height * 0.4, height * 0.6, (garden, x, z) => garden.IsGrown(x, z));
        Assert.True(near > 0.75 && near > edge && edge > 0.15, $"{near} then {edge}");
        Assert.Equal(0, Share(height, Grove.Reach(height) * 1.3, 60, (garden, x, z) => garden.PlantAt(x, z, Kinds) != null));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(28)]
    [InlineData(54)]
    public void PlantsAreSeenWithoutCoveringTheGround(int height) =>
        Assert.InRange(Share(height, 0, height * 0.5, (garden, x, z) => garden.PlantAt(x, z, Kinds) != null), 0.12, 0.4);

    [Fact]
    public void ItNeverStopsAsADisc() => Assert.All(Enumerable.Range(1, 30), seed =>
    {
        var garden = Around(seed, 40);
        var ends = Within(60).Where(at => garden.IsGrown(at.X, at.Z)).GroupBy(at => (int)((Math.Atan2(at.Z, at.X) / Math.Tau + 1) * 12) % 12).Select(way => way.Max(at => Math.Sqrt(at.X * at.X + at.Z * at.Z))).ToList();
        Assert.True(ends.Max() > ends.Min() * 1.25);
    });

    [Fact]
    public void AGardenHoldsManyKinds() =>
        Assert.All(Enumerable.Range(1, 30), seed => Assert.True(Within(30).Select(at => Around(seed, 28).PlantAt(at.X, at.Z, Kinds)).OfType<int>().Distinct().Count() >= 4));

    [Fact]
    public void OneKindKeepsTogether()
    {
        var garden = Around(3, 54);
        var pairs = Within(30).Select(at => (Here: garden.PlantAt(at.X, at.Z, Kinds), Beside: garden.PlantAt(at.X + 1, at.Z, Kinds))).Where(pair => pair is { Here: not null, Beside: not null }).ToList();
        Assert.InRange(pairs.Average(pair => pair.Here == pair.Beside ? 1 : 0), 0.45, 0.95);
    }

    [Fact]
    public void TwoFlowersComeFromAround()
    {
        string[] growing = ["rose", "woad", "daisy", "heather", "tulip"], sown = ["daisy", "lupine"];
        var picked = Enumerable.Range(1, 40).Select(seed => Overgrowth.Locals(seed, growing, sown).ToList()).ToList();
        Assert.All(picked, two => Assert.Equal(2, two.Distinct().Count()));
        Assert.Equal(["heather", "rose", "tulip", "woad"], picked.SelectMany(two => two).Distinct().Order());
        Assert.Equal(picked[4], Overgrowth.Locals(5, growing.Reverse(), sown));
        Assert.Equal(["rose"], Overgrowth.Locals(5, ["rose", "daisy"], sown));
        Assert.Empty(Overgrowth.Locals(5, [], sown));
    }

    [Fact]
    public void GrassGrowsAtEveryHeight() =>
        Assert.Equal(Overgrowth.GrassHeights, Within(25).Select(at => Around(1, 40).GrassAt(at.X, at.Z)).Distinct().Count());
}
