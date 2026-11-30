using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class LayoutTests
{
    const double Near = 1e-9;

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
    public void TheFirstDotOfAPlaceIsItsNorth()
    {
        var (x, z) = Layout.PlaceCentre(4);
        var top = Layout.DotCentre(4, 0);
        Assert.Equal(x, top.X, Near);
        Assert.Equal(z - Layout.DotRing, top.Z, Near);
        Assert.Equal((x, z), Layout.DotCentre(4, Figure.Middle));
    }

    [Fact]
    public void EveryDotIsFoundWhereItIs()
    {
        for (int place = 0; place < Layout.Places; place++)
            for (int dot = 0; dot < Figure.Dots; dot++)
            {
                var (x, z) = Layout.DotCentre(place, dot);
                Assert.Equal(place, Layout.PlaceAt(x + 0.5, z - 0.5));
                Assert.Equal(dot, Layout.DotAt(place, x + 0.5, z - 0.5));
            }
    }

    [Fact]
    public void PlacesNeitherTouchNorLeaveTheCircle()
    {
        for (int a = 0; a < Layout.Places; a++)
        {
            var (ax, az) = Layout.PlaceCentre(a);
            Assert.True(Distance(ax, az, Layout.Centre, Layout.Centre) + Layout.PlaceRadius < Layout.OuterRing);
            for (int b = a + 1; b < Layout.Places; b++)
            {
                var (bx, bz) = Layout.PlaceCentre(b);
                Assert.True(Distance(ax, az, bx, bz) > 2 * Layout.PlaceRadius);
            }
        }
    }

    [Fact]
    public void TheRingIsOneClosedLoopOfVoxels()
    {
        var ring = (from x in Enumerable.Range(0, Layout.Size)
                    from z in Enumerable.Range(0, Layout.Size)
                    where Layout.InRing(x, z)
                    select (x, z)).ToHashSet();
        Assert.InRange(ring.Count, 120, 180);
        Assert.All(ring, v => Assert.True(Layout.InRing(Layout.Size - 1 - v.x, v.z) && Layout.InRing(v.z, v.x)));

        var reached = new HashSet<(int, int)> { ring.First() };
        var todo = new Stack<(int x, int z)>(reached);
        while (todo.Count > 0)
        {
            var (x, z) = todo.Pop();
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (ring.Contains((x + dx, z + dz)) && reached.Add((x + dx, z + dz))) todo.Push((x + dx, z + dz));
        }
        Assert.Equal(ring.Count, reached.Count);
    }

    [Fact]
    public void TheRingStaysOnTheGrid()
    {
        Assert.False(Layout.InRing(-1, 24));
        Assert.False(Layout.InRing(Layout.Size, 24));
        Assert.False(Layout.InRing(24, 24));
    }

    [Fact]
    public void BetweenPlacesThereIsNothing()
    {
        Assert.Null(Layout.PlaceAt(1, 1));
        Assert.Null(Layout.DotAt(Layout.Heart, 26, 24));
    }

    static double Distance(double x1, double z1, double x2, double z2) => Math.Sqrt((x1 - x2) * (x1 - x2) + (z1 - z2) * (z1 - z2));
}
