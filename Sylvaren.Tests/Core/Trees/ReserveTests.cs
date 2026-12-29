using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class ReserveTests
{
    static readonly Family[] all = Enum.GetValues<Family>();

    static double DaysToFill(int height, double share)
    {
        double now = 0;
        int days = 0;
        for (; now < Reserve.Most(height); days++) now = Reserve.MagicAfter(now, 1, share, height);
        return days;
    }

    [Fact]
    public void ABiggerTreeHoldsMore() =>
        Assert.Equal(Growth.Heights.Select(Reserve.Most).Order().Distinct(), Growth.Heights.Select(Reserve.Most));

    [Theory]
    [InlineData(10)]
    [InlineData(28)]
    [InlineData(70)]
    public void AnySizeFillsInTenDaysAtBestAndAYearWithoutRunes(int height)
    {
        double best = Reserve.LitShare(all, _ => Grove.MostPoints, height);
        Assert.Equal(1, best);
        Assert.InRange(DaysToFill(height, best), 10, 11);
        Assert.InRange(DaysToFill(height, 0), 108, 109);
    }

    [Fact]
    public void EachRuneFillsAQuarter() => Assert.All(Growth.Heights, height => Assert.Equal(0.25, Reserve.LitShare([Family.Water], _ => Grove.MostPoints, height)));

    [Fact]
    public void TheSameRuneTwiceIsWorthOne() =>
        Assert.Equal(Reserve.LitShare([Family.Water], _ => 100, 40), Reserve.LitShare([Family.Water, Family.Water], _ => 100, 40));

    [Fact]
    public void ARuneWithoutItsFamilyBringsNothing() => Assert.Equal(0, Reserve.LitShare(all, _ => 0, 40));

    [Fact]
    public void ABigTreeAsksMoreOfEachFamily()
    {
        Assert.Equal(1, Reserve.Level(40, 28));
        Assert.True(Reserve.Level(40, 40) < 1);
        Assert.Equal(1, Reserve.Level(100, 70));
    }

    [Fact]
    public void AFullReserveGrowsBackAQuarter() => Assert.Equal(1000, Reserve.Most(40) / Reserve.CostPerBlock(40, 4000), 6);

    [Fact]
    public void EveryFamilyHasARuneOfTheWorld()
    {
        Assert.All(all, family => Assert.Equal(family, Reserve.FamilyOf(Reserve.RuneOf(family))));
        Assert.All(all, family => Assert.Contains(Rune.All, rune => rune.Code == Reserve.RuneOf(family)));
        Assert.Null(Reserve.FamilyOf("luna"));
        Assert.Null(Reserve.FamilyOf(null));
    }
}
