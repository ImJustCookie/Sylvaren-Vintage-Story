using Sylvaren.Core.Book;

namespace Sylvaren.Tests.Core.Book;

public class DyeTests
{
    static readonly (double, double, double) plum = (0x7a / 255.0, 0x3e / 255.0, 0x6e / 255.0);

    [Theory]
    [InlineData(0.80, 0.18, 0.20)]
    [InlineData(0.94, 0.92, 0.86)]
    [InlineData(0.52, 0.38, 0.62)]
    [InlineData(0.50, 0.66, 0.30)]
    [InlineData(0.28, 0.52, 0.34)]
    [InlineData(0.88, 0.66, 0.28)]
    [InlineData(0.76, 0.82, 0.92)]
    public void NoTreeMakesItPalerOrBrighter(double r, double g, double b)
    {
        var dyed = Dye.Of(plum, (r, g, b));
        Assert.True(Dye.Light(dyed) <= Dye.Light(plum) + 1e-9);
        Assert.True(Dye.Brightest(dyed) <= Dye.Brightest(plum) + 1e-9);
    }

    [Theory]
    [InlineData(0.80, 0.18, 0.20)]
    [InlineData(0.94, 0.92, 0.86)]
    [InlineData(0.76, 0.82, 0.92)]
    public void EvenAPaleTreeGivesAColour(double r, double g, double b)
    {
        var dyed = Dye.Of(plum, (r, g, b));
        Assert.True(Math.Min(dyed.R, Math.Min(dyed.G, dyed.B)) < 0.6 * Dye.Brightest(dyed));
        Assert.Equal(r > b, dyed.R > dyed.B);
    }

    [Fact]
    public void OnlyTheMarksOfASkinAreDyed()
    {
        var (grey, mark, yew) = ((0.71, 0.68, 0.65), (0.82, 0.33, 0.09), (0.28, 0.52, 0.34));
        Assert.Equal(grey, Dye.OfMark(grey, yew));
        Assert.Equal(Dye.Of(mark, yew), Dye.OfMark(mark, yew));
    }

    [Fact]
    public void BlackStaysBlack() => Assert.Equal((0, 0, 0), Dye.Of((0, 0, 0), (0.8, 0.2, 0.2)));
}
