namespace Sylvaren.Core.Trees;

// what comes down with a cut: every piece beside it that no longer stands on anything
public static class Fall
{
    // from the top down
    public static IReadOnlyList<Spot> Logs(IReadOnlySet<Spot> cut, Func<Spot, bool> isWood, Func<Spot, bool> isGround)
    {
        var seen = new HashSet<Spot>(cut);
        var loose = new List<Spot>();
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
    public static IReadOnlyList<Spot> Leaves(Wood wood, Leaves leaves, IReadOnlySet<Spot> gone)
    {
        var bearers = Room.Bearers(wood.Logs, block => wood.Twigs.Contains(block) || leaves.Blocks.Contains(block));
        return [.. wood.Twigs.Concat(leaves.Blocks).Where(leaf => bearers.TryGetValue(leaf, out var log) && gone.Contains(log)).OrderByDescending(leaf => leaf.Y)];
    }
}
