using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class UndergrowthTests
{
    const int Reach = 30;

    static IEnumerable<(int X, int Z, double Blocks)> Ground =>
        from x in Enumerable.Range(-Reach, 2 * Reach) from z in Enumerable.Range(-Reach, 2 * Reach) select (x, z, Math.Sqrt(x * x + z * z));

    static double ShareOfFlowers(double from, double to)
    {
        var ground = Enumerable.Range(1, 8).SelectMany(seed => Ground.Where(at => at.Blocks >= from && at.Blocks < to).Select(at => (seed, at))).ToList();
        return ground.Average(spot => Undergrowth.HasFlower(spot.seed, spot.at.X, spot.at.Z, spot.at.Blocks / Reach) ? 1 : 0);
    }

    [Fact]
    public void FlowersAreThickNearTheTrunkAndThinFurtherOut()
    {
        Assert.InRange(ShareOfFlowers(2, 8), 0.12, 0.35);
        Assert.InRange(ShareOfFlowers(20, 28), 0.01, 0.12);
        Assert.Equal(0, ShareOfFlowers(Reach, Reach + 10));
    }

    [Fact]
    public void NeighboursAreMostlyOfOneKind() =>
        Assert.True(Ground.Average(at => Undergrowth.DriftingKindAt(3, at.X, at.Z, 5) == Undergrowth.DriftingKindAt(3, at.X + 1, at.Z, 5) ? 1 : 0) > 0.5);

    [Fact]
    public void EveryKindIsThere() =>
        Assert.Equal(5, Enumerable.Range(1, 5).SelectMany(seed => Ground.Select(at => Undergrowth.DriftingKindAt(seed, at.X, at.Z, 5))).Distinct().Count());

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void TheCircleIsRoughAndBroken(int seed)
    {
        var circle = Ground.Where(at => Undergrowth.IsOnUnevenCircle(seed, at.X, at.Z, Reach)).ToList();
        Assert.InRange(circle.Count, 60, 320);
        Assert.InRange(circle.Max(at => at.Blocks) - circle.Min(at => at.Blocks), 3, 12);
        // it goes most of the way round, not all of it
        Assert.InRange(circle.Select(at => (int)Math.Floor(Math.Atan2(at.Z, at.X) / Math.Tau * 24)).Distinct().Count(), 12, 24);
    }

    [Fact]
    public void NoCircleIsLikeAnother() =>
        Assert.Contains(Ground, at => Undergrowth.IsOnUnevenCircle(1, at.X, at.Z, Reach) != Undergrowth.IsOnUnevenCircle(2, at.X, at.Z, Reach));
}
