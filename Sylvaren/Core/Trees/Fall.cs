namespace Sylvaren.Core.Trees;

public static class Fall
{
    public static IReadOnlyList<Spot> LooseLogsTopDown(IReadOnlySet<Spot> cut, Func<Spot, bool> isWood, Func<Spot, bool> isGround)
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

    public static IReadOnlyList<Spot> LeavesLeftWithoutWood(Wood wood, Leaves leaves, IReadOnlySet<Spot> gone)
    {
        var bearers = Room.NearestBearers(wood.Logs, block => wood.Twigs.Contains(block) || leaves.Blocks.Contains(block));
        return [.. wood.Twigs.Concat(leaves.Blocks).Where(leaf => bearers.TryGetValue(leaf, out var log) && gone.Contains(log)).OrderByDescending(leaf => leaf.Y)];
    }
}
