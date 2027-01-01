using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class SupplyTests
{
    static readonly Supply supply = new(Left: 40, Day: 10, PerDay: 5, Most: 100);

    [Fact]
    public void ItFillsWithTheDaysAndNeverOverflows()
    {
        Assert.Equal(55, supply.On(13).Left);
        Assert.Equal(100, supply.On(500).Left);
    }

    [Fact]
    public void NoDayCountsTwice() => Assert.Equal(supply.On(14), supply.On(11).On(12.5).On(14));

    [Fact]
    public void AClockSetBackTakesNothing() => Assert.Equal(40, supply.On(2).Left);

    [Fact]
    public void ItGivesOnlyWhatItHas()
    {
        Assert.Equal(0, supply.Without(40)!.Value.Left);
        Assert.Null(supply.Without(40.1));
    }

    [Fact]
    public void APlaceSetFreeFillsFromThatDayOnly()
    {
        var held = (supply with { Most = 50 }).On(500);
        Assert.Equal(50, held.Left);
        Assert.Equal(60, (held with { Most = 100 }).On(502).Left);
    }

    [Fact]
    public void WhatIsSpentFarAwayGrowsBack() => Assert.Equal(30, supply.Without(20)!.Value.On(12).Left);
}
