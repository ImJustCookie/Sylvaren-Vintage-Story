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
    [InlineData(-3, 0.6f, 1, true, false)]
    [InlineData(28, 0.6f, 1, true, false)]
    [InlineData(12, 0.1f, 1, true, false)]
    [InlineData(12, 0.6f, 9, true, false)]
    [InlineData(12, 0.6f, 1, false, false)]
    public void OnlyMildLandSuitsIt(float temperature, float rain, int slope, bool isFertile, bool suits) =>
        Assert.Equal(suits, Wilderness.Suits(temperature, rain, slope, isFertile));

    [Fact]
    public void NoneNearSpawnNorNearAnother()
    {
        Assert.False(Wilderness.IsFarEnough((1000, 0), (0, 0), []));
        Assert.True(Wilderness.IsFarEnough((1300, 0), (0, 0), []));
        Assert.False(Wilderness.IsFarEnough((3700, 0), (0, 0), [(1300, 0)]));
        Assert.True(Wilderness.IsFarEnough((3900, 0), (0, 0), [(1300, 0)]));
    }
}
