using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

// sets the foot of a tree on uneven ground: the trunk goes straight down to it, short roots hold it
public static class Footing
{
    // as deep as the wood goes down, and as high as a root climbs
    public const int Deepest = 12, Highest = 6;

    // a root ends at a higher step
    const int Climb = 1, Drop = 3;

    // ground: the first free height over a column, 0 at the foot, null over a drop
    public static (HashSet<(int X, int Y, int Z)> Logs, IReadOnlySet<(int X, int Y, int Z)> Trunk, HeartPlace? Heart) Of(Wood wood, (int X, int Y, int Z) side, Func<int, int, int?> ground)
    {
        var known = new Dictionary<(int X, int Z), int?>();
        int? Floor(int x, int z) => known.TryGetValue((x, z), out var floor) ? floor : known[(x, z)] = ground(x, z);

        var logs = wood.Bare.Where(log => log.Y >= 0).ToHashSet();
        var foot = logs.Where(log => log.Y == 0).Select(log => (log.X, log.Z)).ToHashSet();
        foreach (var (x, z) in foot)
        {
            // over a drop it ends in strands
            int low = Floor(x, z) ?? -1 - (int)(5 * Cell.Noise(wood.Seed, x, 0, z, 3));
            for (int y = -1; y >= low; y--) logs.Add((x, y, z));
        }
        var open = logs.Where(log => Floor(log.X, log.Z) is not { } floor || log.Y >= floor).ToHashSet();
        // beside a cliff the trunk goes on through the rock, or its top would hang
        if (Held(open).Count == open.Count) logs = open;
        var heart = HeartRoom.Make(logs, wood.Twigs, wood.Height, side, Floor);
        var trunk = Held(logs);
        logs = [.. trunk];
        foreach (var (path, radius) in wood.Roots) Lay(logs, foot, path, radius[0], heart, Floor);
        return (Held(logs), trunk, heart);
    }

    // thick and high against the trunk, one block at its end
    static void Lay(HashSet<(int X, int Y, int Z)> logs, HashSet<(int X, int Z)> foot, IReadOnlyList<Vector3> path, float radius, HeartPlace? heart, Func<int, int, int?> floor)
    {
        var way = Vector2.Normalize(new(path[^1].X - path[0].X, path[^1].Z - path[0].Z));
        float tall = 1 + 1.3f * radius, reach = 1.5f + 2.8f * radius, gone = 0;
        (int X, int Z, int Low, int Top)? last = null;
        var ways = Enumerable.Range(1, path.Count - 1).SelectMany(s => Wood.LimbOf(path[s - 1] with { Y = 0 }, path[s] with { Y = 0 }, 0, 0)).Select(at => (at.X, at.Z)).Distinct();
        foreach (var (x, z) in ways.SkipWhile(foot.Contains))
        {
            if (foot.Contains((x, z))) continue;
            if (floor(x, z) is not { } low || gone >= reach || heart?.IsBefore(x, z) == true) return;
            if (last is { } was)
            {
                if (low > was.Low + Climb || low < was.Low - Drop) return;
                gone += 1 + 0.5f * Math.Abs(low - was.Low);
            }
            float left = Math.Max(0, 1 - gone / reach), wide = 0.7f * radius * left;
            int top = low + Math.Max(1, (int)MathF.Round(tall * MathF.Pow(left, 1.8f))) - 1;
            // up a slope it goes into the ground, down one its steps hold on to each other
            top = last is { } before ? Math.Clamp(top, before.Low, before.Top) : Math.Min(top, Highest + 1);
            if (top < low) return;
            for (int y = low; y <= top; y++) logs.Add((x, y, z));
            for (int dx = -(int)wide; dx <= wide; dx++)
                for (int dz = -(int)wide; dz <= wide; dz++)
                {
                    // a crest, lower on its sides
                    float side = MathF.Abs(dx * way.Y - dz * way.X) / wide;
                    if (side is 0 or > 1 || MathF.Abs(dx * way.X + dz * way.Y) > 0.75f || heart?.IsBefore(x + dx, z + dz) == true || floor(x + dx, z + dz) is not { } under || low - under > Drop) continue;
                    int edge = low + (int)MathF.Round((top - low + 1) * (1 - 0.7f * side)) - 1;
                    for (int y = under; y <= edge; y++) logs.Add((x + dx, y, z + dz));
                }
            last = (x, z, low, top);
        }
    }

    // nothing hangs beside it, nor comes out of the ground further on
    static HashSet<(int X, int Y, int Z)> Held(HashSet<(int X, int Y, int Z)> logs)
    {
        var start = logs.Contains((0, 0, 0)) ? (0, 0, 0) : logs.MinBy(log => log.X * log.X + log.Y * log.Y + log.Z * log.Z);
        var held = new HashSet<(int X, int Y, int Z)> { start };
        var next = new Queue<(int X, int Y, int Z)>(held);
        while (next.TryDequeue(out var log))
            foreach (var near in Cell.Around(log))
                if (logs.Contains(near) && held.Add(near)) next.Enqueue(near);
        return held;
    }
}
