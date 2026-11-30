using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class CircleInkTests
{
    static (int, int) Cell((double X, double Z) at) => ((int)Math.Floor(at.X), (int)Math.Floor(at.Z));

    [Fact]
    public void ABlankCircleHasNoInk() => Assert.Empty(CircleInk.Voxels(new Circle()));

    [Fact]
    public void AStrokeJoinsItsTwoDots()
    {
        var circle = new Circle();
        circle.SetFigure(3, default(Figure).With(0, Figure.Middle));
        var ink = CircleInk.Voxels(circle);
        Assert.True(Near(ink, Layout.DotCentre(3, 0)));
        Assert.True(Near(ink, Layout.DotCentre(3, Figure.Middle)));
        Assert.False(Near(ink, Layout.DotCentre(3, 3)));
    }

    static bool Near(HashSet<(int X, int Z)> ink, (double X, double Z) dot)
    {
        var (x, z) = Cell(dot);
        return ink.Any(v => Math.Abs(v.X - x) <= 1 && Math.Abs(v.Z - z) <= 1);
    }

    [Theory]
    [InlineData(Mark.Dot, 1)]
    [InlineData(Mark.BigDot, 9)]
    [InlineData(Mark.Ring, 8)]
    [InlineData(Mark.DoubleRing, 16)]
    public void EachMarkHasItsOwnShape(Mark mark, int voxels)
    {
        var circle = new Circle();
        circle.SetFigure(Layout.Heart, default(Figure).WithMark(Figure.Middle, mark));
        var ink = CircleInk.Voxels(circle);
        Assert.Equal(voxels, ink.Count);
        Assert.Equal(mark != Mark.Ring && mark != Mark.DoubleRing, ink.Contains(Cell(Layout.PlaceCentre(Layout.Heart))));
    }

    [Fact]
    public void ALineStopsShortOfTheRunes()
    {
        var circle = new Circle();
        circle.AddLine(Layout.Heart, 1);
        var ink = CircleInk.Voxels(circle);
        Assert.NotEmpty(ink);
        foreach (var place in new[] { Layout.Heart, 1 })
        {
            var (x, z) = Layout.PlaceCentre(place);
            Assert.All(ink, v => Assert.True(Math.Sqrt((v.X + 0.5 - x) * (v.X + 0.5 - x) + (v.Z + 0.5 - z) * (v.Z + 0.5 - z)) > Layout.DotRing + 0.5));
        }
    }

    [Fact]
    public void InkStaysOnTheGrid()
    {
        var circle = new Circle();
        var full = default(Figure);
        for (int dot = 0; dot < Figure.RingDots; dot++) full = full.With(dot, (dot + 1) % Figure.RingDots).With(dot, Figure.Middle).WithMark(dot, Mark.DoubleRing);
        for (int place = 0; place < Layout.Places; place++) circle.SetFigure(place, full);
        Assert.All(CircleInk.Voxels(circle), v => Assert.True(Layout.InGrid(v.X, v.Z)));
    }
}
