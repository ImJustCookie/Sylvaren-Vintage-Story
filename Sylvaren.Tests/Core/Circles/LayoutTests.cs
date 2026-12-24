using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class LayoutTests
{
    const double Near = 1e-9;

    static double FromCentre((double X, double Z) p) => Geometry.Distance(p, (Layout.Centre, Layout.Centre));

    [Fact]
    public void TheHeartIsInTheMiddle() => Assert.Equal((24.0, 24.0), Layout.PlaceCentre(Layout.Heart));

    [Fact]
    public void ThePlacesGoRoundClockwiseFromTheNorth()
    {
        var north = Layout.PlaceCentre(1);
        var east = Layout.PlaceCentre(3);
        var south = Layout.PlaceCentre(5);
        Assert.Equal(24, north.X, Near);
        Assert.Equal(9, north.Z, Near);
        Assert.Equal(39, east.X, Near);
        Assert.Equal(39, south.Z, Near);
    }

    [Fact]
    public void ARuneFacesOutward()
    {
        for (int place = 1; place < Layout.Places; place++)
            Assert.True(FromCentre(Layout.DotCentre(place, 0)) > FromCentre(Layout.PlaceCentre(place)) + Layout.RuneRadius);
        var heart = Layout.DotCentre(Layout.Heart, 0, 1);
        Assert.Equal(Layout.Centre, heart.X, Near);
        Assert.Equal(Layout.Centre - Layout.RuneRadius, heart.Z, Near);
    }

    [Fact]
    public void EachSizeIsAFifthBigger()
    {
        Assert.Equal(Layout.RuneRadius * 1.2, Layout.LetterRadius(2), Near);
        Assert.Equal(Layout.RuneRadius * 1.4, Layout.LetterRadius(Layout.MaxSize), Near);
    }

    [Fact]
    public void ThePlaceUnderTheMouseIsTheNearest()
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            var (x, z) = Layout.PlaceCentre(place);
            Assert.Equal(place, Layout.PlaceAt(x + 1, z - 1));
        }
        Assert.Null(Layout.PlaceAt(1, 1));
    }

    [Fact]
    public void SmallRunesStayInsideTheBorder()
    {
        for (int a = 0; a < Layout.Places; a++)
        {
            Assert.True(FromCentre(Layout.PlaceCentre(a)) + Layout.RuneRadius < Layout.InnerRing);
            for (int b = a + 1; b < Layout.Places; b++)
                Assert.True(Geometry.Distance(Layout.PlaceCentre(a), Layout.PlaceCentre(b)) > 2 * Layout.RuneRadius);
        }
    }

    [Fact]
    public void EveryDotOfAnUprightRuneIsFound()
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
        {
            var (x, y) = Layout.Rosette((0, 0), 1, 0, dot);
            Assert.Equal(dot, Layout.DotOnRune(x + 0.1, y - 0.1));
        }
        Assert.Null(Layout.DotOnRune(0.5, 0));
    }
}
