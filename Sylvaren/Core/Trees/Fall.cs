using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// what comes down with a cut: only what that cut has loosened, a piece left hanging before stays
public sealed class Fall
{
    public Fall(Wood wood, Leaves leaves, IReadOnlySet<(int X, int Y, int Z)> standing, IReadOnlySet<(int X, int Y, int Z)> cut)
    {
        var logs = new HashSet<(int X, int Y, int Z)>();
        var held = new HashSet<(int X, int Y, int Z)>();
        foreach (var start in cut.SelectMany(Cell.Around).Where(standing.Contains))
        {
            if (logs.Contains(start) || held.Contains(start)) continue;
            var piece = PieceOf(start, standing);
            (piece.Any(log => log.Y <= 0) ? held : logs).UnionWith(piece);
        }
        Logs = [.. logs.OrderByDescending(log => log.Y)];
        var bearers = Room.Bearers(wood.Logs, block => wood.Twigs.Contains(block) || leaves.Blocks.Contains(block));
        Leaves = [.. wood.Twigs.Concat(leaves.Blocks).Where(leaf => bearers.TryGetValue(leaf, out var log) && (cut.Contains(log) || logs.Contains(log))).OrderByDescending(leaf => leaf.Y)];
    }

    // from the top down
    public IReadOnlyList<(int X, int Y, int Z)> Logs { get; }

    public IReadOnlyList<(int X, int Y, int Z)> Leaves { get; }

    static HashSet<(int X, int Y, int Z)> PieceOf((int X, int Y, int Z) start, IReadOnlySet<(int X, int Y, int Z)> standing)
    {
        var piece = new HashSet<(int X, int Y, int Z)> { start };
        var next = new Queue<(int X, int Y, int Z)>(piece);
        while (next.TryDequeue(out var log))
            foreach (var near in Cell.Around(log))
                if (standing.Contains(near) && piece.Add(near)) next.Enqueue(near);
        return piece;
    }
}
