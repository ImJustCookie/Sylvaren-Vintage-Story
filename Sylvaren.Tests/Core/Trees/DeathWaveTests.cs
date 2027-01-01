using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class DeathWaveTests
{
    [Fact]
    public void ABiggerTreeKillsFurther() => Assert.All(Growth.Heights.Zip(Growth.Heights.Skip(1)), next =>
    {
        Assert.True(DeathWave.Reach(next.Second) > DeathWave.Reach(next.First));
        Assert.True(DeathWave.Seconds(next.Second) > DeathWave.Seconds(next.First));
    });

    [Fact]
    public void ItOnlyGoesForward() => Assert.All(Growth.Heights, height =>
    {
        var fronts = Enumerable.Range(0, 60).Select(i => DeathWave.BlocksReached(i / 10f, height)).ToList();
        Assert.Equal(0, fronts[0]);
        Assert.Equal(DeathWave.Reach(height), fronts[^1]);
        Assert.All(fronts.Zip(fronts.Skip(1)), pair => Assert.True(pair.Second >= pair.First));
    });

    [Fact]
    public void AllKeepTheSameTime() => Assert.All(Growth.Heights, height => Assert.All(new[] { 0.1f, 0.4f, 0.8f }, far =>
        Assert.Equal(far * DeathWave.Reach(height), DeathWave.BlocksReached(DeathWave.SecondsToReach(far, height), height), 0.01f)));

    [Fact]
    public void ItsLightFades() => Assert.All(Growth.Heights, height =>
    {
        Assert.Equal(1, DeathWave.Strength(0, height));
        Assert.Equal(0, DeathWave.Strength(DeathWave.Seconds(height) + DeathWave.Fading, height));
    });
}
