using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class GladeTests
{
    static double OpenAt(int seed, int height, double angle) =>
        Enumerable.Range(1, 80).First(far => !Glade.IsOpen(seed, height, (int)(far * Math.Cos(angle)), (int)(far * Math.Sin(angle))));

    static Spot[] TreeAt(int x, int tall) => [.. Enumerable.Range(0, tall).Select(y => (x, y, 0))];

    [Theory]
    [InlineData(28)]
    [InlineData(70)]
    public void TheForestNeverOpensAsADisc(int height) => Assert.All(Enumerable.Range(1, 50), seed =>
    {
        var around = Enumerable.Range(0, 32).Select(way => OpenAt(seed, height, way * Math.Tau / 32)).ToList();
        Assert.True(around.Max() > around.Min() * 1.4);
    });

    [Fact]
    public void NoTreeStandsAtTheFoot() => Assert.All(Enumerable.Range(1, 50), seed => Assert.False(Glade.HasRoomFor(seed, 10, TreeAt(4, 3), [])));

    [Fact]
    public void OnlyALowTreeStaysUnderAHighCrown()
    {
        int seed = Enumerable.Range(1, 200).First(seed => !Glade.IsOpen(seed, 70, 30, 0));
        Assert.True(Glade.HasRoomFor(seed, 70, TreeAt(30, 12), []));
        Assert.False(Glade.HasRoomFor(seed, 70, TreeAt(30, 25), []));
    }

    [Fact]
    public void BranchesNearTheCrownCountToo()
    {
        int seed = Enumerable.Range(1, 200).First(seed => !Glade.IsOpen(seed, 28, 26, 0));
        Assert.True(Glade.HasRoomFor(seed, 28, TreeAt(26, 12), [(24, 11, 0)]));
        Assert.False(Glade.HasRoomFor(seed, 28, TreeAt(26, 12), [(21, 11, 0)]));
    }

    [Fact]
    public void TheForestStaysFurtherOut() => Assert.True(Glade.HasRoomFor(1, 28, TreeAt(60, 25), []));
}
