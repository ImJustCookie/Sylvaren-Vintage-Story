namespace Sylvaren.Core.Trees;

// what comes down with a cut: every piece beside it that no longer stands on anything
public static class Fall
{
    // from the top down
    public static IReadOnlyList<(int X, int Y, int Z)> Logs(IReadOnlySet<(int X, int Y, int Z)> cut, Func<(int X, int Y, int Z), bool> isWood, Func<(int X, int Y, int Z), bool> isGround)
    {
        var seen = new HashSet<(int X, int Y, int Z)>(cut);
        var loose = new List<(int X, int Y, int Z)>();
        foreach (var start in cut.SelectMany(Cell.Around))
        {
            if (seen.Contains(start) || !isWood(start)) continue;
            var piece = Cell.Reached([start], log => !seen.Contains(log) && isWood(log));
            seen.UnionWith(piece);
            if (!piece.Any(log => isGround((log.X, log.Y - 1, log.Z)))) loose.AddRange(piece);
        }
        return [.. loose.OrderByDescending(log => log.Y)];
    }

    // the leaves that hung from what is gone
    public static IReadOnlyList<(int X, int Y, int Z)> Leaves(Wood wood, Leaves leaves, IReadOnlySet<(int X, int Y, int Z)> gone)
    {
        var bearers = Room.Bearers(wood.Logs, block => wood.Twigs.Contains(block) || leaves.Blocks.Contains(block));
        return [.. wood.Twigs.Concat(leaves.Blocks).Where(leaf => bearers.TryGetValue(leaf, out var log) && gone.Contains(log)).OrderByDescending(leaf => leaf.Y)];
    }
}
