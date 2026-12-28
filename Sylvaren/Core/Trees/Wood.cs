using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

// the skeleton in blocks at a given height, the foot in block 0 0 0
public sealed class Wood
{
    public const float FullHeight = 70;

    const int FirstTwigs = 8, OldHeight = 54;

    readonly Skeleton tree;
    readonly float height, size, many;
    readonly float[] load;
    readonly HashSet<(int X, int Y, int Z)> logs = [], twigs = [];
    readonly List<(Vector3 At, float Grown)> tips = [];

    public Wood(Skeleton tree, float height)
    {
        this.tree = tree;
        this.height = height;
        size = height / FullHeight;
        many = MathF.Max(FirstTwigs, tree.Twigs.Count * 1.12f * MathF.Pow(size, 1.7f));
        load = new float[tree.Joints.Count];
        GrowTwigs();
        Branches();
        Roots();
        if (height >= OldHeight && !(height >= FullHeight && (Flatten(4, 5) || Flatten(4, 6)))) Flatten(3, 5);
        twigs.ExceptWith(logs);
    }

    // what is left of it
    internal Wood(Wood whole, IReadOnlySet<(int X, int Y, int Z)> standing) : this(whole, whole.logs.Where(standing.Contains), whole.twigs.Where(standing.Contains)) { }

    Wood(Wood whole, IEnumerable<(int X, int Y, int Z)> logs, IEnumerable<(int X, int Y, int Z)> twigs)
    {
        (tree, height, size, many, load, tips) = (whole.tree, whole.height, whole.size, whole.many, whole.load, whole.tips);
        (this.logs, this.twigs) = ([.. logs], [.. twigs]);
    }

    // the same tree with its foot on uneven ground
    public Wood On(Func<int, int, int?> ground) => new(this, Footing.Of(logs, ground), twigs);

    public IReadOnlySet<(int X, int Y, int Z)> Logs => logs;

    // branches too thin for a log
    public IReadOnlySet<(int X, int Y, int Z)> Twigs => twigs;

    // where its twigs end, and how far each has grown, up to 1
    public IReadOnlyList<(Vector3 At, float Grown)> Tips => tips;

    // how wide the leaves of a twig spread, wider when there are few twigs
    public float Tuft => MathF.Max(1.9f, 1.25f * (tree.Wide + 0.1f) * Widening * height * MathF.Sqrt(1.25f / MathF.Min(many, tree.Twigs.Count)));

    public float Height => height;

    public float Size => size;

    public int Seed => tree.Seed;

    float Widening => 0.80f + 0.20f * MathF.Min(1, size);

    // a joint carries every twig that hangs from it
    void GrowTwigs()
    {
        for (int i = 0; i < tree.Twigs.Count && i < many; i++)
        {
            float grown = i < FirstTwigs ? 1 : Math.Clamp((many - i) / (1 + 0.12f * many), 0, 1);
            if (grown < 0.15f) continue;
            var (first, last) = tree.Twigs[i];
            int tip = first + (int)((last - first) * grown);
            for (int n = tip; n >= 0; n = tree.Joints[n].Parent) load[n] += grown;
            tips.Add((At(tip), grown));
        }
    }

    void Branches()
    {
        float thinnestLog = 0.17f + 0.14f * MathF.Min(1, size);
        for (int n = 1; n < load.Length; n++)
        {
            if (load[n] <= 0) continue;
            int from = tree.Joints[n].Parent;
            if (n <= Skeleton.TrunkSteps || Radius(n) >= thinnestLog) Limb(At(from), At(n), Radius(from), Radius(n));
            else twigs.UnionWith(Line(At(from), At(n)));
        }
    }

    void Roots()
    {
        float trunk = Radius(0), reach = height * (0.5f + 0.5f * size);
        if (trunk <= 1.3f) return;
        foreach (var path in tree.RootPaths)
            for (int s = 1; s < path.Length; s++)
            {
                float radius = trunk * (0.46f - 0.30f * s / path.Length);
                if (radius > 0.4f) Limb(path[s - 1] * reach, path[s] * reach, radius, radius);
            }
    }

    // an old trunk has three by three flat blocks of bark somewhere low, for its heart
    bool Flatten(int width, int highest)
    {
        var places = from log in logs.Where(log => log.Y >= 2 && log.Y <= highest).Order()
                     from side in Cell.Sides.Where(side => side.Y == 0)
                     let missing = Missing(new HeartPlace(log, side, width))
                     where missing != null
                     select missing;
        var fewest = places.MinBy(missing => missing.Count);
        logs.UnionWith(fewest ?? []);
        return fewest != null;
    }

    // the logs to add for a flat place there, null if something is in front or nothing behind
    List<(int X, int Y, int Z)>? Missing(HeartPlace place)
    {
        var side = place.Side;
        var missing = new List<(int X, int Y, int Z)>();
        foreach (var at in place.Blocks)
        {
            for (int far = 1; far <= 3; far++)
                if ((at.X + side.X * far, at.Y, at.Z + side.Z * far) is var ahead && (logs.Contains(ahead) || twigs.Contains(ahead))) return null;
            if (logs.Contains(at)) continue;
            if (!logs.Contains((at.X - side.X, at.Y, at.Z - side.Z))) return null;
            missing.Add(at);
        }
        return missing;
    }

    float Radius(int joint)
    {
        float radius = 0.155f * tree.Stout * MathF.Pow(load[joint], 0.57f);
        if (joint > Skeleton.TrunkSteps) return radius;
        // the trunk widens at its foot
        float down = 1 - joint / (float)Skeleton.TrunkSteps;
        return radius * (1 + (0.16f * down + 0.45f * MathF.Pow(down, 6)) * MathF.Min(1, size * 1.6f));
    }

    Vector3 At(int joint)
    {
        var at = tree.Joints[joint].At;
        // a young trunk stands straighter
        float bent = Math.Clamp(1.5f * size - 0.1f, 0, 1);
        if (joint <= Skeleton.TrunkSteps) return InBlocks(new(at.X * bent, at.Y, at.Z * bent));

        // the crown widens and its rim comes down with age, high enough to walk under
        var fork = tree.Fork;
        float x = at.X - fork.X, z = at.Z - fork.Z;
        float rim = MathF.Min(1, (x * x + z * z) / (tree.Wide * tree.Wide));
        float y = at.Y + 0.09f * Young(0.5f) * rim;
        return InBlocks(new(fork.X * bent + x * Widening, MathF.Max(y, 0.44f * Young(0.35f)), fork.Z * bent + z * Widening));
    }

    // 1 for a small tree, 0 once grown
    float Young(float span) => 1 - Math.Clamp((size - 0.15f) / span, 0, 1);

    Vector3 InBlocks(Vector3 at) => new Vector3(0.5f, 0, 0.5f) + height * at;

    void Limb(Vector3 a, Vector3 b, float from, float to)
    {
        logs.UnionWith(Line(a, b));
        // a thin limb stays one log wide
        if (from < 0.75f) return;
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a, b) / 0.4f));
        for (int s = 0; s <= steps; s++) Ball(Vector3.Lerp(a, b, s / (float)steps), from + (to - from) * s / steps);
    }

    void Ball(Vector3 middle, float radius)
    {
        var (low, high) = (Cell.Of(middle - new Vector3(radius)), Cell.Of(middle + new Vector3(radius)));
        for (int x = low.X; x <= high.X; x++)
            for (int y = low.Y; y <= high.Y; y++)
                for (int z = low.Z; z <= high.Z; z++)
                    if (Vector3.DistanceSquared(new(x + 0.5f, y + 0.5f, z + 0.5f), middle) <= radius * radius) logs.Add((x, y, z));
    }

    // each block shares a face with the one before
    static IEnumerable<(int X, int Y, int Z)> Line(Vector3 a, Vector3 b)
    {
        int steps = Math.Max(1, (int)(Vector3.Distance(a, b) * 8));
        var last = Cell.Of(a);
        yield return last;
        for (int s = 1; s <= steps; s++)
        {
            var next = Cell.Of(Vector3.Lerp(a, b, s / (float)steps));
            if (next.X != last.X) yield return last = (next.X, last.Y, last.Z);
            if (next.Z != last.Z) yield return last = (last.X, last.Y, next.Z);
            if (next.Y != last.Y) yield return last = next;
        }
    }
}
