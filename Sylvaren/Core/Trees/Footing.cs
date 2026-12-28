using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// sets the foot of a tree on uneven ground: the trunk goes down to it, thin roots follow it
public static class Footing
{
    // as deep as a root goes down, and as high as it climbs
    public const int Deepest = 8, Highest = 4;

    const int Thin = 2;

    // ground: the first free height over a column, 0 at the foot, null over a drop
    public static HashSet<(int X, int Y, int Z)> Of(IReadOnlySet<(int X, int Y, int Z)> wood, Func<int, int, int?> ground)
    {
        var logs = wood.Where(log => log.Y >= 0).ToHashSet();
        var roots = new Dictionary<(int X, int Z), (int Low, int High)>();
        foreach (var (x, _, z) in logs.Where(log => log.Y == 0).ToList())
        {
            int tall = Enumerable.Range(0, Thin + 1).TakeWhile(y => logs.Contains((x, y, z))).Count();
            bool isThin = tall <= Thin && (x, z) != (0, 0);
            if (ground(x, z) is not { } floor)
            {
                if (isThin) Lift(x, z, tall);
            }
            else if (!isThin)
                for (int y = -1; y >= floor; y--) logs.Add((x, y, z));
            else if (floor != 0)
            {
                Lift(x, z, tall);
                roots[(x, z)] = (floor, floor + tall - 1);
            }
        }
        foreach (var (at, (low, high)) in roots)
        {
            // down to the lower ones beside it, so that a root is not broken by a step
            int joined = Beside(at).Where(roots.ContainsKey).Select(near => roots[near].High).Append(low).Min();
            for (int y = Math.Min(low, joined); y <= high; y++) logs.Add((at.X, y, at.Z));
        }
        return Held(logs);

        void Lift(int x, int z, int tall)
        {
            for (int y = 0; y < tall; y++) logs.Remove((x, y, z));
        }
    }

    static IEnumerable<(int X, int Z)> Beside((int X, int Z) at) => Cell.Sides.Where(side => side.Y == 0).Select(side => (at.X + side.X, at.Z + side.Z));

    // the end of a root past a drop goes too
    static HashSet<(int X, int Y, int Z)> Held(HashSet<(int X, int Y, int Z)> logs)
    {
        var held = new HashSet<(int X, int Y, int Z)> { (0, 0, 0) };
        var next = new Queue<(int X, int Y, int Z)>(held);
        while (next.TryDequeue(out var log))
            foreach (var near in Cell.Around(log))
                if (logs.Contains(near) && held.Add(near)) next.Enqueue(near);
        return held;
    }
}
