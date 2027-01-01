using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class EmberTests
{
    const int Side = 2;

    static double OnBorder(double turn, double radius = Gap.RadiusOfBorder)
    {
        double angle = Gap.Centre(Side) + turn * 2 * Math.PI;
        return Ember.ReachedAt(Layout.Centre + Math.Cos(angle) * radius, Layout.Centre + Math.Sin(angle) * radius, Side);
    }

    [Fact]
    public void ItStartsWhereTheCircleWasClosedAndEndsInTheMiddle()
    {
        Assert.Equal(0, OnBorder(0), 6);
        Assert.Equal(Ember.Arrives, Ember.ReachedAt(Layout.Centre, Layout.Centre, Side), 6);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.35)]
    public void ItRunsBothWaysRoundTheBorder(double turn) => Assert.Equal(OnBorder(turn), OnBorder(-turn), 6);

    [Fact]
    public void TheWholeBorderBurnsBeforeTheInside()
    {
        Assert.True(OnBorder(0.25) < OnBorder(0.5));
        Assert.True(OnBorder(0.5) <= OnBorder(0, 20));
        Assert.True(OnBorder(0, 20) < OnBorder(0, 8));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.4)]
    [InlineData(Ember.Arrives)]
    public void EverythingIsColdAtTheEnd(double reachedAt) => Assert.Equal(1, Ember.AgeAt(reachedAt, 1, false)!.Value, 6);

    [Fact]
    public void AnEmberThatDiesStaysNearWhereItStarted()
    {
        Assert.Null(Ember.AgeAt(0.5, 1, true));
        Assert.InRange(Ember.DiesAt, OnBorder(Gap.Half / (2 * Math.PI)), OnBorder(1.5 * Gap.Half / (2 * Math.PI)));
        Assert.Equal(1, Ember.AgeAt(Ember.DiesAt, Ember.Lasts(true), true)!.Value, 6);
        Assert.True(Ember.Lasts(true) < 0.5 * Ember.Lasts(false));
    }

    [Fact]
    public void ItHurriesRoundTheBorder() => Assert.True(OnBorder(0.5) - OnBorder(0.4) < OnBorder(0.2) - OnBorder(0.1));

    [Fact]
    public void TheLightGrowsAndGoesOutWithADyingEmber()
    {
        Assert.Equal(0, Ember.LightAt(0, false), 6);
        Assert.True(Ember.LightAt(0.3, false) < Ember.LightAt(0.7, false));
        Assert.Equal(0, Ember.LightAt(Ember.Lasts(true), true), 6);
        Assert.All(Enumerable.Range(0, 101), i => Assert.InRange(Ember.LightAt(i / 100.0, false), 0, 1));
    }

    [Fact]
    public void TheCloudGrowsAsTheChalkBurnsThenDrawsTogether()
    {
        double[] shares = [.. Enumerable.Range(0, 101).Select(i => Ember.CloudAt(i / 100.0).Share)];
        Assert.Equal(shares.Order(), shares);
        Assert.Equal(0, Ember.CloudAt(Ember.Flight).Share, 6);
        Assert.Equal(1, Ember.CloudAt(Ember.Arrives).Share, 6);
        Assert.True(Ember.CloudAt(0.3).Width < Ember.CloudAt(Ember.Arrives).Width);
        Assert.True(Ember.CloudAt(1).Width < 0.5 * Ember.CloudAt(Ember.Arrives).Width);
    }

    [Fact]
    public void ItCoolsDown()
    {
        float[] birch = [0.88f, 0.66f, 0.28f];
        double[] greens = [.. new[] { 0, 0.2, 0.4, 0.6, 0.9 }.Select(age => Ember.Colour(birch, age).G)];
        Assert.Equal(greens.OrderDescending(), greens);
    }
}
