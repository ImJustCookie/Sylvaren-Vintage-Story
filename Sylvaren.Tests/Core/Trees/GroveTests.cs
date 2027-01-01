using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class GroveTests
{
    static readonly Grove perfect = With([.. Enum.GetValues<Life>().Select(life => (life, 20, 9999))]);

    static Grove With(params (Life Life, int Kinds, int OfEach)[] living) =>
        new(living.SelectMany(some => Enumerable.Range(0, some.Kinds).Select(kind => (some.Life, Kind: $"kind{kind}", some.OfEach)))
            .ToDictionary(found => (found.Life, found.Kind), found => found.OfEach));

    [Fact]
    public void RazedLandIsWorthNothing() => Assert.Equal(0, With().Richness);

    [Fact]
    public void NoFamilyGoesAboveItsMost() =>
        Assert.All(Enum.GetValues<Family>(), family => Assert.Equal(Grove.MostPoints, perfect.Points(family)));

    [Fact]
    public void MoreOfOneKindSoonAddsNothing() => Assert.Equal(With((Life.Flower, 1, 10)).Richness, With((Life.Flower, 1, 9999)).Richness);

    [Theory]
    [InlineData(Life.Flower)]
    [InlineData(Life.Crop)]
    [InlineData(Life.Berry)]
    [InlineData(Life.WildPlant)]
    public void OneSortOfPlantIsNotAGarden(Life life) => Assert.Equal(40, With((life, 20, 9999)).Points(Family.Plants));

    [Fact]
    public void ThreeSortsOfPlantsAre() =>
        Assert.Equal(Grove.MostPoints, With((Life.Flower, 4, 10), (Life.Crop, 3, 10), (Life.Berry, 3, 5)).Points(Family.Plants));

    [Fact]
    public void FruitTreesCountAsTrees() => Assert.Equal(75, With((Life.Tree, 1, 600), (Life.FruitTree, 9, 60)).Points(Family.Trees));

    [Fact]
    public void ALakeIsHalfOfWhatWaterGives()
    {
        Assert.Equal(50, With((Life.Water, 1, 9999)).Points(Family.Water));
        Assert.Equal(Grove.MostPoints, With((Life.Water, 1, 100), (Life.WaterPlant, 4, 8)).Points(Family.Water));
    }

    [Fact]
    public void AHerdOfOneSpeciesIsAQuarter() => Assert.Equal(25, With((Life.Animal, 1, 30)).Points(Family.Animals));

    [Fact]
    public void AWoodWithFernsIsEnoughForTwentyEight() =>
        Assert.Equal(28, Growth.HeightAt(500, With((Life.Tree, 2, 600), (Life.WildPlant, 2, 10)).Richness, 0));

    [Fact]
    public void OneFamilyAloneStopsAtTwentyEight() => Assert.Equal(28, Growth.HeightAt(500, With((Life.Tree, 20, 9999)).Richness, 0));

    [Fact]
    public void APerfectGardenStopsAtForty() => Assert.Equal(40, Growth.HeightAt(500, perfect.Richness, 0));

    [Fact]
    public void ARicherGardenIsFasterUpToFullPace()
    {
        Assert.Equal(0.35, With().AgeingPace, 6);
        Assert.InRange(With((Life.Water, 1, 100)).AgeingPace, 0.6, 0.7);
        Assert.Equal(3, perfect.AgeingPace, 6);
    }

    [Theory]
    [InlineData(18, 1)]
    [InlineData(28, 8 / 3.0)]
    [InlineData(40, 8)]
    [InlineData(54, 17)]
    [InlineData(70, 35)]
    public void MonthsFromATreeOfTenInAPerfectGarden(int height, double months) =>
        Assert.Equal(months, (Growth.MonthsAt(height) - Growth.MonthsAt(10)) / perfect.AgeingPace, 6);

    [Fact]
    public void ABiggerTreeLooksFurther() => Assert.All(Growth.Heights.Zip(Growth.Heights.Skip(1)), pair => Assert.True(Grove.Reach(pair.First) < Grove.Reach(pair.Second)));
}
