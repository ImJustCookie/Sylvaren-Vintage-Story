using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class BarrenTests
{
    static readonly int reach = DeathWave.Reach(40);

    static readonly (int X, int Z)[] land = [.. from x in Enumerable.Range(-36, 73) from z in Enumerable.Range(-36, 73) select (x, z)];

    [Fact]
    public void TheTrunkStandsOnThePoorestGround()
    {
        Assert.Equal("verylow", Barren.SoilAt(3, 1, 0, reach, "medium"));
        Assert.True(Barren.Kills(3, 1, 0, reach));
    }

    [Fact]
    public void NothingChangesFurtherOut() => Assert.All(land.Where(at => at.X * at.X + at.Z * at.Z >= reach * reach), at =>
    {
        Assert.Equal("medium", Barren.SoilAt(3, at.X, at.Z, reach, "medium"));
        Assert.False(Barren.Kills(3, at.X, at.Z, reach));
    });

    [Theory]
    [InlineData("high")]
    [InlineData("compost")]
    [InlineData("verylow")]
    public void WhatAPlayerBroughtStays(string soil) => Assert.All(land, at => Assert.Equal(soil, Barren.SoilAt(3, at.X, at.Z, reach, soil)));

    // it starts again after a stop
    [Fact]
    public void TwiceIsNoWorse() => Assert.All(land, at =>
    {
        string once = Barren.SoilAt(3, at.X, at.Z, reach, "medium");
        Assert.Equal(once, Barren.SoilAt(3, at.X, at.Z, reach, once));
    });

    [Fact]
    public void SomePlantsLive()
    {
        var near = land.Where(at => at.X * at.X + at.Z * at.Z < reach * reach).ToList();
        Assert.InRange(near.Count(at => Barren.Kills(3, at.X, at.Z, reach)) / (double)near.Count, 0.25, 0.75);
    }
}
