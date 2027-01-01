using Sylvaren.Core.Chalk;

namespace Sylvaren.Tests.Core.Chalk;

public class ChalkInkTests
{
    static IEnumerable<ChalkInk> All() => ChalkInk.Colours.SelectMany(c => new[] { new ChalkInk(false, c), new ChalkInk(true, c) });

    [Fact]
    public void EveryInkSurvivesBeingSaved()
    {
        foreach (var ink in All()) Assert.Equal(ink, ChalkInk.FromByte(ink.ToByte()));
    }

    [Fact]
    public void EveryInkIsFoundFromItsCodes()
    {
        foreach (var ink in All()) Assert.Equal(ink, ChalkInk.FromCodes(ink.Kind, ink.ColourCode));
    }

    [Theory]
    [InlineData("plain", "teal")]
    [InlineData("glowing", "red")]
    [InlineData("magic", "")]
    public void UnknownCodesGiveNoInk(string kind, string colour) => Assert.Null(ChalkInk.FromCodes(kind, colour));

    [Fact]
    public void AnUnknownColourGivesNoInk() => Assert.Null(ChalkInk.FromByte(0x80 | 40));

    [Fact]
    public void PlainAndTemporalChalkShareTheirDyeColour()
    {
        Assert.Equal(11, ChalkInk.Colours.Length);
        foreach (var colour in ChalkInk.Colours) Assert.Equal(new ChalkInk(false, colour).Rgb, new ChalkInk(true, colour).Rgb);
    }

    [Fact]
    public void OldDrawingsAreMagicWhite() => Assert.Equal(new ChalkInk(true, ChalkColour.White), ChalkInk.MagicWhite);

    static readonly ChalkInk blue = new(true, ChalkColour.Blue), red = new(true, ChalkColour.Red), green = new(true, ChalkColour.Green);

    [Fact]
    public void TheMostUsedInkWins() => Assert.Equal(red, ChalkInk.MostUsedOr([blue, red, red], green));

    [Fact]
    public void ATieGoesToTheClosingStick() => Assert.Equal(red, ChalkInk.MostUsedOr([blue, red], red));

    [Fact]
    public void ATieWithoutTheClosingStickGoesToPaletteOrder() => Assert.Equal(blue, ChalkInk.MostUsedOr([red, blue], green));
}
