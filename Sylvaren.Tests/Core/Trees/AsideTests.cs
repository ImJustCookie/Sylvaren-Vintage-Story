using Sylvaren.Core.Trees;

namespace Sylvaren.Tests.Core.Trees;

public class AsideTests
{
    static bool IsTrunk(Spot cell) => Math.Abs(cell.X) <= 1 && Math.Abs(cell.Z) <= 1;

    static Spot? MoveFrom(Spot[] body, Func<Spot, bool>? isWall = null) =>
        Aside.NearestMove(body, cell => cell.Y >= 0 && !IsTrunk(cell) && isWall?.Invoke(cell) != true, cell => cell.Y == -1);

    [Fact]
    public void ABeastStepsJustOutOfTheTrunk() => Assert.Equal((1, 0, 0), MoveFrom([(1, 0, 0), (1, 1, 0)]));

    [Fact]
    public void NoPartOfItStaysInside() => Assert.Equal((3, 0, 0), MoveFrom([(-1, 0, 0), (0, 0, 0)], cell => cell.X < 0 || cell.Z != 0));

    [Fact]
    public void ItNeverStandsOnNothing() => Assert.Equal(0, MoveFrom([(0, 0, 0)])!.Value.Y);

    [Fact]
    public void ShutInAllAroundItStays() => Assert.Null(MoveFrom([(0, 0, 0)], _ => true));
}
