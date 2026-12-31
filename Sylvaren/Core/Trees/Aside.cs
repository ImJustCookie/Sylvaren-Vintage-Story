namespace Sylvaren.Core.Trees;

public static class Aside
{
    const int Reach = 10, Climb = 3;

    static readonly Spot[] moves =
        [.. from x in Enumerable.Range(-Reach, 2 * Reach + 1)
            from y in Enumerable.Range(-Climb, 2 * Climb + 1)
            from z in Enumerable.Range(-Reach, 2 * Reach + 1)
            orderby x * x + y * y + z * z
            select (x, y, z)];

    public static Spot? NearestMove(IReadOnlyCollection<Spot> body, Func<Spot, bool> isFree, Func<Spot, bool> isFloor)
    {
        int feet = body.Min(cell => cell.Y);
        foreach (var move in moves)
        {
            var moved = body.Select(cell => (cell.X + move.X, Y: cell.Y + move.Y, cell.Z + move.Z)).ToList();
            if (moved.All(isFree) && moved.Any(cell => cell.Y == feet + move.Y && isFloor(Cell.Beside(cell, (0, -1, 0))))) return move;
        }
        return null;
    }
}
