using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class GrowthTests
{
    const int Plenty = 1000;

    [Theory]
    [InlineData(0.9, 0)]
    [InlineData(1, 10)]
    [InlineData(8.9, 18)]
    [InlineData(9, 28)]
    [InlineData(106, 70)]
    [InlineData(500, 70)]
    public void InARichGardenATreeIsAsTallAsItsAge(double age, int height) => Assert.Equal(height, Growth.HeightAt(age, Plenty, 0));

    [Theory]
    [InlineData(0, 18)]
    [InlineData(60, 28)]
    [InlineData(250, 40)]
    [InlineData(420, 54)]
    [InlineData(540, 70)]
    public void AnOldTreeIsAsTallAsItsGardenAllows(int richness, int height)
    {
        Assert.Equal(height, Growth.HeightAt(500, richness, 0));
        if (richness > 0) Assert.True(Growth.HeightAt(500, richness - 1, 0) < height);
    }

    [Fact]
    public void ATreeNeverShrinks() => Assert.All(Growth.Heights, height => Assert.Equal(height, Growth.HeightAt(0, 0, height)));

    [Fact]
    public void ATallTreeGoesOnOnceItsGardenIsRich()
    {
        Assert.Equal(40, Growth.HeightAt(500, 0, 40));
        Assert.Equal(54, Growth.HeightAt(500, 420, 40));
    }

    [Fact]
    public void ATreePlantedTallHasTheAgeOfIt()
    {
        Assert.All(Growth.Heights, height => Assert.Equal(height, Growth.HeightAt(Growth.MonthsAt(height), Plenty, 0)));
        Assert.Equal(Growth.MonthsAt(28), Growth.MonthsAt(35));
    }

    [Fact]
    public void ATreeKnowsWhatComesNext()
    {
        Assert.Equal((28, 9, 60), Growth.NextStage(18));
        Assert.Null(Growth.NextStage(70));
    }

    [Fact]
    public void MonthsCountForMoreInAFineGarden()
    {
        Assert.Equal(6, Growth.AgeAfter(4, 2, 1, 18), 6);
        Assert.Equal(5, Growth.AgeAfter(4, 2, 0.5, 18), 6);
    }

    [Fact]
    public void ALongWaitDoesNotSkipASize() => Assert.Equal(9, Growth.AgeAfter(4, 500, 1, 18), 6);

    [Fact]
    public void AGiantStopsAgeing() => Assert.Equal(106, Growth.AgeAfter(106, 500, 1, 70), 6);
}
