using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class LeafShadeTests
{
    static readonly (int X, int Y, int Z)[] cells = [.. from x in Enumerable.Range(-20, 40) from y in Enumerable.Range(100, 30) from z in Enumerable.Range(-20, 40) select (x, y, z)];

    static float At((int X, int Y, int Z) cell) => LeafShade.At(cell.X, cell.Y, cell.Z);

    [Fact]
    public void ShadesStayInRange() => Assert.All(cells, cell => Assert.InRange(At(cell), 0, 1));

    [Fact]
    public void ATreeHasDeepAndClearLeaves()
    {
        Assert.InRange(cells.Count(cell => At(cell) < 0.35f), cells.Length / 20, cells.Length / 2);
        Assert.InRange(cells.Count(cell => At(cell) > 0.65f), cells.Length / 20, cells.Length / 2);
    }

    [Fact]
    public void NeighboursAreClose() => Assert.True(cells.Average(cell => Math.Abs(At(cell) - At((cell.X + 1, cell.Y, cell.Z)))) < 0.1);

    [Fact]
    public void TheTopIsLighterThanTheFoot()
    {
        float foot = cells.Average(cell => LeafShade.At(cell.X, cell.Y, cell.Z, 0, 0)), top = cells.Average(cell => LeafShade.At(cell.X, cell.Y, cell.Z, 1, 0));
        Assert.True(top > foot + 0.3f);
    }
}
