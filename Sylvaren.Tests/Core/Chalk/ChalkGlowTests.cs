using Sylvaren.Core.Chalk;

namespace Sylvaren.Tests.Core.Chalk;

public class ChalkGlowTests
{
    static readonly ChalkInk blue = new(true, ChalkColour.Blue), red = new(true, ChalkColour.Red), plain = new(false, ChalkColour.Blue);

    [Fact]
    public void AFewMarksGiveNoLight() => Assert.Null(ChalkGlow.Of(Enumerable.Repeat(blue, ChalkGlow.MarksPerLevel - 1)));

    [Fact]
    public void EveryHandfulOfMarksGivesALevel() => Assert.Equal((blue, 2), ChalkGlow.Of(Enumerable.Repeat(blue, ChalkGlow.MarksPerLevel * 2)));

    [Fact]
    public void ChalkNeverShinesMuch() => Assert.Equal(ChalkGlow.MaxLevel, ChalkGlow.Of(Enumerable.Repeat(blue, 1000))!.Value.Level);

    [Fact]
    public void PlainChalkGivesNoLight() => Assert.Null(ChalkGlow.Of(Enumerable.Repeat(plain, 1000)));

    [Fact]
    public void TheLightTakesTheMostUsedInk() =>
        Assert.Equal(red, ChalkGlow.Of(Enumerable.Repeat(red, 20).Concat(Enumerable.Repeat(blue, 12)))!.Value.Ink);
}
