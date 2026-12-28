using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

// the skeleton in blocks at a given height, the foot in block 0 0 0
public sealed class Wood
{
    public const float FullHeight = 70;

    const int FirstTwigs = 8;

    readonly Skeleton tree;
    readonly float height, size, many;
    readonly float[] load;
    readonly HashSet<(int X, int Y, int Z)> logs = [], twigs = [];

    // without its roots nor the bark its heart needs
    readonly IReadOnlySet<(int X, int Y, int Z)> bare;
    readonly List<(Vector3[] Path, float[] Radius)> roots = [];
    readonly Func<int, int, int?>? ground;
    readonly List<(Vector3 At, float Grown)> tips = [];

    public Wood(Skeleton tree, float height) : this(tree, height, float.MaxValue)
    {
        bare = logs.ToHashSet();
        Heart = HeartRoom.Make(logs, twigs, height, HeartRoom.SideOf(tree, (_, _) => 0), (_, _) => 0);
        Trunk = logs.ToHashSet();
        SpreadRoots();
        twigs.ExceptWith(logs);
    }

    // its branches up to there
    Wood(Skeleton tree, float height, float top)
    {
        this.tree = tree;
        this.height = height;
        size = height / FullHeight;
        many = MathF.Max(FirstTwigs, tree.Twigs.Count * 1.12f * MathF.Pow(size, 1.7f));
        load = new float[tree.Joints.Count];
        GrowTwigs();
        Branches(top);
        Trunk = bare = logs;
    }

    // what is left of it
    internal Wood(Wood whole, IReadOnlySet<(int X, int Y, int Z)> standing) : this(whole, whole.logs.Where(standing.Contains), whole.twigs.Where(standing.Contains)) { }

    Wood(Wood whole, IEnumerable<(int X, int Y, int Z)> logs, IEnumerable<(int X, int Y, int Z)> twigs)
    {
        (tree, height, size, many, load, tips) = (whole.tree, whole.height, whole.size, whole.many, whole.load, whole.tips);
        (bare, roots, ground, Trunk, Heart) = (whole.bare, whole.roots, whole.ground, whole.Trunk, whole.Heart);
        (this.logs, this.twigs) = ([.. logs], [.. twigs]);
    }

    Wood(Wood flat, Func<int, int, int?> ground, (int X, int Y, int Z) side) : this(flat, flat.bare, flat.twigs)
    {
        this.ground = ground;
        roots = [];
        if (bare.Where(log => log.Y == 0).Concat(flat.logs.Where(log => log.Y == 0)).All(log => ground(log.X, log.Z) == 0))
        {
            Heart = HeartRoom.Make(logs, twigs, height, side, ground);
            Trunk = logs.ToHashSet();
            SpreadRoots();
            logs.RemoveWhere(log => log.Y < 0);
        }
        else
        {
            SpreadRoots();
            (logs, Trunk, Heart) = Footing.Of(this, side, ground);
        }
        twigs.ExceptWith(logs);
    }

    // the same tree with its foot on uneven ground, its heart on the side it already had
    public Wood On(Func<int, int, int?> ground, (int X, int Y, int Z)? side = null) => new(this, ground, side ?? HeartRoom.SideOf(tree, ground));

    internal static Wood FootOf(Skeleton tree, float height) => new(tree, height, Footing.Highest + HeartPlace.ReachAt(height) + 4);

    // the first free height there, 0 at the foot, null over a drop
    public int? GroundAt(int x, int z) => ground == null ? 0 : ground(x, z);

    public bool IsOnFlatGround => ground == null;

    // all of it but its roots
    public IReadOnlySet<(int X, int Y, int Z)> Trunk { get; }

    // the best place for it, null when there is none
    public HeartPlace? Heart { get; }

    internal IReadOnlySet<(int X, int Y, int Z)> Bare => bare;

    // as they run on flat ground
    public IReadOnlyList<(Vector3[] Path, float[] Radius)> Roots => roots;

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

    void Branches(float top)
    {
        float thinnestLog = 0.17f + 0.14f * MathF.Min(1, size);
        for (int n = 1; n < load.Length; n++)
        {
            if (load[n] <= 0) continue;
            int from = tree.Joints[n].Parent;
            if (Math.Min(At(from).Y, At(n).Y) > top) continue;
            if (n <= Skeleton.TrunkSteps || Radius(n) >= thinnestLog) Limb(At(from), At(n), Radius(from), Radius(n));
            else twigs.UnionWith(Line(At(from), At(n)));
        }
    }

    void SpreadRoots()
    {
        float thick = Radius(0), reach = height * (0.5f + 0.5f * size);
        if (thick <= 1.3f) return;
        foreach (var path in tree.RootPaths)
        {
            float[] radius = [.. Enumerable.Range(0, path.Length).Select(s => thick * (0.46f - 0.30f * s / path.Length)).TakeWhile((wide, s) => s == 0 || wide > 0.4f)];
            roots.Add(([.. path.Take(radius.Length).Select(at => at * reach)], radius));
            for (int s = 1; s < radius.Length; s++)
            {
                var limb = LimbOf(path[s - 1] * reach, path[s] * reach, radius[s], radius[s]).ToList();
                // it would hide the heart
                if (limb.Any(log => Heart?.IsBefore(log.X, log.Z) == true)) break;
                logs.UnionWith(limb);
            }
        }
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

    void Limb(Vector3 a, Vector3 b, float from, float to) => logs.UnionWith(LimbOf(a, b, from, to));

    internal static IEnumerable<(int X, int Y, int Z)> LimbOf(Vector3 a, Vector3 b, float from, float to)
    {
        // a thin limb stays one log wide
        if (from < 0.75f) return Line(a, b);
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a, b) / 0.4f));
        return Line(a, b).Concat(Enumerable.Range(0, steps + 1).SelectMany(s => Ball(Vector3.Lerp(a, b, s / (float)steps), from + (to - from) * s / steps)));
    }

    static IEnumerable<(int X, int Y, int Z)> Ball(Vector3 middle, float radius)
    {
        var (low, high) = (Cell.Of(middle - new Vector3(radius)), Cell.Of(middle + new Vector3(radius)));
        for (int x = low.X; x <= high.X; x++)
            for (int y = low.Y; y <= high.Y; y++)
                for (int z = low.Z; z <= high.Z; z++)
                    if (Vector3.DistanceSquared(new(x + 0.5f, y + 0.5f, z + 0.5f), middle) <= radius * radius) yield return (x, y, z);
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
