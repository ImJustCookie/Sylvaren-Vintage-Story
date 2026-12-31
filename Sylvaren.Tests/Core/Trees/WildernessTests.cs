using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class WildernessTests
{
    static readonly Dictionary<int, int> sizes = Enumerable.Range(0, 1000).CountBy(roll => Wilderness.HeightOf(roll / 1000.0)).ToDictionary();

    [Fact]
    public void EverySizeIsFound() => Assert.Equal(Growth.Heights, sizes.Keys.Order());

    [Fact]
    public void MiddleSizesAreTheMostCommon()
    {
        Assert.Equal(28, sizes.MaxBy(size => size.Value).Key);
        Assert.InRange(sizes[18] + sizes[28] + sizes[40], 800, 900);
    }

    [Fact]
    public void BigOnesAreRareAndGiantsRarer()
    {
        Assert.InRange(sizes[54], 50, 80);
        Assert.InRange(sizes[70], 10, 20);
    }

    [Theory]
    [InlineData(12, 0.6f, 1, true, true)]
    [InlineData(-40, 0.6f, 1, true, true)]
    [InlineData(45, 0.6f, 1, true, false)]
    [InlineData(10, 0.1f, 1, true, false)]
    [InlineData(12, 0.6f, 7, true, false)]
    [InlineData(-16, 0.6f, 7, true, true)]
    [InlineData(12, 0.6f, 1, false, false)]
    public void NotEveryLandSuitsIt(float temperature, float rain, int slope, bool isGround, bool suits) =>
        Assert.Equal(suits, Wilderness.Suits(temperature, rain, slope, isGround));

    [Theory]
    [InlineData(26, 0.1f, "bone")]
    [InlineData(20, 0.2f, "bone")]
    [InlineData(20, 0.38f, "blood")]
    [InlineData(26, 0.8f, "oak")]
    [InlineData(12, 0.5f, "oak")]
    [InlineData(12, 0.8f, "birch")]
    [InlineData(12, 0.75f, "oak")]
    [InlineData(2, 0.5f, "yew")]
    [InlineData(-10, 0.5f, "yew")]
    [InlineData(-16, 0.5f, "night")]
    [InlineData(-22, 0.5f, "silver")]
    public void EachLandHasItsColor(float temperature, float rain, string color) => Assert.Equal(color, Wilderness.ColorOf(temperature, rain));

    [Fact]
    public void NoneNearSpawnNorNearAnother()
    {
        Assert.False(Wilderness.IsFarEnough((1000, 0), (0, 0), [], 2500));
        Assert.True(Wilderness.IsFarEnough((1300, 0), (0, 0), [], 2500));
        Assert.False(Wilderness.IsFarEnough((3700, 0), (0, 0), [(1300, 0)], 2500));
        Assert.True(Wilderness.IsFarEnough((3900, 0), (0, 0), [(1300, 0)], 2500));
    }

    [Fact]
    public void TheServerChoosesHowFarApart()
    {
        Assert.True(Wilderness.IsFarEnough((1000, 0), (0, 0), [(0, 1500)], 1500));
        Assert.False(Wilderness.IsFarEnough((1000, 0), (0, 0), [(0, 1500)], 2500));
    }
}
