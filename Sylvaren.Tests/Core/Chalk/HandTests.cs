using Sylvaren.Core.Chalk;

namespace Sylvaren.Tests.Core.Chalk;

public class HandTests
{
    static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    [Fact]
    public void TheSameStrokeIsAlwaysDrawnTheSameWay() =>
        Assert.Equal(Hand.Stroke((0, 0), (10, 0), 7), Hand.Stroke((0, 0), (10, 0), 7));

    [Fact]
    public void NoTwoStrokesAreQuiteAlike()
    {
        var shapes = Enumerable.Range(0, 10).Select(seed => Hand.Stroke((0, 0), (10, 0), seed).ToList()).ToList();
        Assert.True(shapes.Distinct(new ListComparer()).Count() > 5);
    }

    [Fact]
    public void AStrokeStaysCloseToWhereItWasMeant()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var points = Hand.Stroke((0, 0), (10, 0), seed).ToList();
            Assert.True(Distance(points[0], (0, 0)) <= 10 * Hand.Overshoot + 0.01);
            Assert.True(Distance(points[^1], (10, 0)) <= 10 * Hand.Overshoot + 0.01);
            Assert.All(points, p => Assert.True(Math.Abs(p.Y) <= 10 * Hand.Bow));
        }
    }

    sealed class ListComparer : IEqualityComparer<List<(double X, double Y)>>
    {
        public bool Equals(List<(double X, double Y)>? a, List<(double X, double Y)>? b) => a!.SequenceEqual(b!);
        public int GetHashCode(List<(double X, double Y)> list) => list.Count;
    }
}
