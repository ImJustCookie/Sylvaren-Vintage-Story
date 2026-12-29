using System.Numerics;

namespace Sylvaren.Core.Trees;

public static class Footing
{
    public const int DeepestFoot = 12, HighestRoot = 6;

    const int MostUpPerStep = 1, MostDownPerStep = 3;

    public static (HashSet<Spot> Logs, IReadOnlySet<Spot> Trunk, HeartPlace? Heart) OnGround(Wood wood, Spot side, Func<int, int, int?> ground)
    {
        var known = new Dictionary<(int X, int Z), int?>();
        int? Floor(int x, int z) => known.TryGetValue((x, z), out var floor) ? floor : known[(x, z)] = ground(x, z);

        var logs = wood.WithoutRootsOrHeart.Where(log => log.Y >= 0).ToHashSet();
        var foot = logs.Where(log => log.Y == 0).Select(log => (log.X, log.Z)).ToHashSet();
        foreach (var (x, z) in foot)
        {
            int low = Floor(x, z) ?? -1 - (int)(5 * Cell.Noise(wood.Seed, x, 0, z, 3));
            for (int y = -1; y >= low; y--) logs.Add((x, y, z));
        }
        var open = logs.Where(log => Floor(log.X, log.Z) is not { } floor || log.Y >= floor).ToHashSet();
        // beside a cliff the trunk goes on through the rock, or its top would hang
        if (HeldByFoot(open).Count == open.Count) logs = open;
        var heart = HeartRoom.FlattenBark(logs, wood.Twigs, wood.Height, side, Floor);
        var trunk = HeldByFoot(logs);
        logs = [.. trunk];
        foreach (var (path, radius) in wood.Roots) LayRoot(logs, foot, path, radius[0], heart, Floor);
        return (HeldByFoot(logs), trunk, heart);
    }

    static void LayRoot(HashSet<Spot> logs, HashSet<(int X, int Z)> foot, IReadOnlyList<Vector3> path, float radius, HeartPlace? heart, Func<int, int, int?> floor)
    {
        var way = Vector2.Normalize(new(path[^1].X - path[0].X, path[^1].Z - path[0].Z));
        float tall = 1 + 1.3f * radius, reach = 1.5f + 2.8f * radius, gone = 0;
        (int X, int Z, int Low, int Top)? last = null;
        var ways = Enumerable.Range(1, path.Count - 1).SelectMany(s => Wood.BlocksOfLimb(path[s - 1] with { Y = 0 }, path[s] with { Y = 0 }, 0, 0)).Select(at => (at.X, at.Z)).Distinct();
        foreach (var (x, z) in ways.SkipWhile(foot.Contains))
        {
            if (foot.Contains((x, z))) continue;
            if (floor(x, z) is not { } low || gone >= reach || heart?.IsJustInFront(x, z) == true) return;
            if (last is { } was)
            {
                if (low > was.Low + MostUpPerStep || low < was.Low - MostDownPerStep) return;
                gone += 1 + 0.5f * Math.Abs(low - was.Low);
            }
            float left = Math.Max(0, 1 - gone / reach), wide = 0.7f * radius * left;
            int top = low + Math.Max(1, (int)MathF.Round(tall * MathF.Pow(left, 1.8f))) - 1;
            top = last is { } before ? Math.Clamp(top, before.Low, before.Top) : Math.Min(top, HighestRoot + 1);
            if (top < low) return;
            for (int y = low; y <= top; y++) logs.Add((x, y, z));
            for (int dx = -(int)wide; dx <= wide; dx++)
                for (int dz = -(int)wide; dz <= wide; dz++)
                {
                    float side = MathF.Abs(dx * way.Y - dz * way.X) / wide;
                    if (side is 0 or > 1 || MathF.Abs(dx * way.X + dz * way.Y) > 0.75f || heart?.IsJustInFront(x + dx, z + dz) == true || floor(x + dx, z + dz) is not { } under || low - under > MostDownPerStep) continue;
                    int edge = low + (int)MathF.Round((top - low + 1) * (1 - 0.7f * side)) - 1;
                    for (int y = under; y <= edge; y++) logs.Add((x + dx, y, z + dz));
                }
            last = (x, z, low, top);
        }
    }

    static HashSet<Spot> HeldByFoot(HashSet<Spot> logs)
    {
        var start = logs.Contains((0, 0, 0)) ? (0, 0, 0) : logs.MinBy(log => log.X * log.X + log.Y * log.Y + log.Z * log.Z);
        return Cell.Reached([start], logs.Contains);
    }
}
