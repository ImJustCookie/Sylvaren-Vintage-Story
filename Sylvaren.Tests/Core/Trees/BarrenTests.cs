using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class BarrenTests
{
    static readonly int reach = DeathWave.Reach(40);

    static readonly (int Far, int? Grass, bool Dies)[] land = [.. from x in Enumerable.Range(-36, 73)
                                                                  from z in Enumerable.Range(-36, 73)
                                                                  let grass = Barren.GrassLeftAt(3, x, z, reach)
                                                                  select ((int)Math.Sqrt(x * x + z * z), grass, grass is { } left && Barren.KillsPlantAt(3, x, z, left))];

    [Fact]
    public void TheTrunkStandsInDeadLeaves() => Assert.All(land.Where(at => at.Far < 4), at => Assert.Equal((0, true), (at.Grass, at.Dies)));

    [Fact]
    public void NothingChangesFurtherOut() => Assert.All(land.Where(at => at.Far >= reach), at => Assert.Null(at.Grass));

    [Fact]
    public void GrassComesBackLittleByLittle()
    {
        var rings = land.Where(at => at.Far < reach).GroupBy(at => at.Far / 4).OrderBy(ring => ring.Key).Select(ring => ring.Average(at => at.Grass ?? Barren.MostGrass + 1)).ToList();
        Assert.All(rings.Zip(rings.Skip(1)), pair => Assert.InRange(pair.Second - pair.First, 0, 2.5));
        Assert.Equal(Barren.MostGrass + 1, land.Where(at => at.Grass != null).Select(at => at.Grass).Distinct().Count());
    }

    [Theory]
    [InlineData("high", false)]
    [InlineData("compost", false)]
    [InlineData("medium", true)]
    public void WhatAPlayerBroughtStays(string soil, bool dies) => Assert.Equal(dies, Barren.IsWildSoil(soil));

    [Fact]
    public void SomePlantsLive()
    {
        var near = land.Where(at => at.Far < reach).ToList();
        Assert.InRange(near.Count(at => at.Dies) / (double)near.Count, 0.25, 0.75);
    }
}
