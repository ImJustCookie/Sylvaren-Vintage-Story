using System.Numerics;

namespace Sylvaren.Core.Trees;

public sealed class Wood
{
    public const float FullHeight = 70;

    const int FirstTwigs = 8;

    readonly Skeleton tree;
    readonly float height, size, twigCount;
    readonly float[] twigsCarried;
    readonly HashSet<Spot> logs = [], twigs = [];

    readonly IReadOnlySet<Spot> withoutRootsOrHeart;
    readonly List<(Vector3[] Path, float[] Radius)> roots = [];
    readonly Func<int, int, int?>? ground;
    readonly List<(Vector3 At, float Grown)> tips = [];

    public Wood(Skeleton tree, float height) : this(tree, height, float.MaxValue)
    {
        withoutRootsOrHeart = logs.ToHashSet();
        Heart = HeartRoom.FlattenBark(logs, twigs, height, HeartRoom.BestSide(tree, (_, _) => 0), (_, _) => 0);
        Trunk = logs.ToHashSet();
        SpreadRoots();
        twigs.ExceptWith(logs);
    }

    Wood(Skeleton tree, float height, float top)
    {
        this.tree = tree;
        this.height = height;
        size = height / FullHeight;
        twigCount = MathF.Max(FirstTwigs, tree.Twigs.Count * 1.12f * MathF.Pow(size, 1.7f));
        twigsCarried = new float[tree.Joints.Count];
        GrowTwigs();
        Branches(top);
        Trunk = withoutRootsOrHeart = logs;
    }

    internal Wood(Wood whole, IReadOnlySet<Spot> standing) : this(whole, whole.logs.Where(standing.Contains), whole.twigs.Where(standing.Contains)) { }

    Wood(Wood whole, IEnumerable<Spot> logs, IEnumerable<Spot> twigs)
    {
        (tree, height, size, twigCount, twigsCarried, tips) = (whole.tree, whole.height, whole.size, whole.twigCount, whole.twigsCarried, whole.tips);
        (withoutRootsOrHeart, roots, ground, Trunk, Heart) = (whole.withoutRootsOrHeart, whole.roots, whole.ground, whole.Trunk, whole.Heart);
        (this.logs, this.twigs) = ([.. logs], [.. twigs]);
    }

    Wood(Wood flat, Func<int, int, int?> ground, Spot side) : this(flat, flat.withoutRootsOrHeart, flat.twigs)
    {
        this.ground = ground;
        roots = [];
        if (withoutRootsOrHeart.Where(log => log.Y == 0).Concat(flat.logs.Where(log => log.Y == 0)).All(log => ground(log.X, log.Z) == 0))
        {
            Heart = HeartRoom.FlattenBark(logs, twigs, height, side, ground);
            Trunk = logs.ToHashSet();
            SpreadRoots();
            logs.RemoveWhere(log => log.Y < 0);
        }
        else
        {
            SpreadRoots();
            (logs, Trunk, Heart) = Footing.OnGround(this, side, ground);
        }
        twigs.ExceptWith(logs);
    }

    public Wood OnGround(Func<int, int, int?> ground, Spot? side = null) => new(this, ground, side ?? HeartRoom.BestSide(tree, ground));

    internal static Wood OnlyFoot(Skeleton tree, float height) => new(tree, height, Footing.HighestRoot + HeartPlace.HighestInReach(height) + 4);

    public int? GroundAt(int x, int z) => ground == null ? 0 : ground(x, z);

    public bool IsOnFlatGround => ground == null;

    public IReadOnlySet<Spot> Trunk { get; }

    public HeartPlace? Heart { get; }

    internal IReadOnlySet<Spot> WithoutRootsOrHeart => withoutRootsOrHeart;

    public IReadOnlyList<(Vector3[] Path, float[] Radius)> Roots => roots;

    public IReadOnlySet<Spot> Logs => logs;

    public IReadOnlySet<Spot> Twigs => twigs;

    public IReadOnlyList<(Vector3 At, float Grown)> Tips => tips;

    public float TuftRadius => MathF.Max(1.9f, 1.25f * (tree.Wide + 0.1f) * Widening * height * MathF.Sqrt(1.25f / MathF.Min(twigCount, tree.Twigs.Count)));

    public float Height => height;

    public float Size => size;

    public int Seed => tree.Seed;

    float Widening => 0.80f + 0.20f * MathF.Min(1, size);

    void GrowTwigs()
    {
        for (int i = 0; i < tree.Twigs.Count && i < twigCount; i++)
        {
            float grown = i < FirstTwigs ? 1 : Math.Clamp((twigCount - i) / (1 + 0.12f * twigCount), 0, 1);
            if (grown < 0.15f) continue;
            var (first, last) = tree.Twigs[i];
            int tip = first + (int)((last - first) * grown);
            for (int n = tip; n >= 0; n = tree.Joints[n].Parent) twigsCarried[n] += grown;
            tips.Add((At(tip), grown));
        }
    }

    void Branches(float top)
    {
        float thinnestLog = 0.17f + 0.14f * MathF.Min(1, size);
        for (int n = 1; n < twigsCarried.Length; n++)
        {
            if (twigsCarried[n] <= 0) continue;
            int from = tree.Joints[n].Parent;
            if (Math.Min(At(from).Y, At(n).Y) > top) continue;
            if (n <= Skeleton.TrunkSteps || Radius(n) >= thinnestLog) AddLimb(At(from), At(n), Radius(from), Radius(n));
            else twigs.UnionWith(JoinedBlocks(At(from), At(n)));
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
                var limb = BlocksOfLimb(path[s - 1] * reach, path[s] * reach, radius[s], radius[s]).ToList();
                if (limb.Any(log => Heart?.IsJustInFront(log.X, log.Z) == true)) break;
                logs.UnionWith(limb);
            }
        }
    }

    float Radius(int joint)
    {
        float radius = 0.155f * tree.Stout * MathF.Pow(twigsCarried[joint], 0.57f);
        if (joint > Skeleton.TrunkSteps) return radius;
        float down = 1 - joint / (float)Skeleton.TrunkSteps;
        return radius * (1 + (0.16f * down + 0.45f * MathF.Pow(down, 6)) * MathF.Min(1, size * 1.6f));
    }

    Vector3 At(int joint)
    {
        var at = tree.Joints[joint].At;
        float bent = Math.Clamp(1.5f * size - 0.1f, 0, 1);
        if (joint <= Skeleton.TrunkSteps) return InBlocks(new(at.X * bent, at.Y, at.Z * bent));

        var fork = tree.Fork;
        float x = at.X - fork.X, z = at.Z - fork.Z;
        float rim = MathF.Min(1, (x * x + z * z) / (tree.Wide * tree.Wide));
        float y = at.Y + 0.09f * Youth(0.5f) * rim;
        return InBlocks(new(fork.X * bent + x * Widening, MathF.Max(y, 0.44f * Youth(0.35f)), fork.Z * bent + z * Widening));
    }

    float Youth(float span) => 1 - Math.Clamp((size - 0.15f) / span, 0, 1);

    Vector3 InBlocks(Vector3 at) => new Vector3(0.5f, 0, 0.5f) + height * at;

    void AddLimb(Vector3 a, Vector3 b, float from, float to) => logs.UnionWith(BlocksOfLimb(a, b, from, to));

    internal static IEnumerable<Spot> BlocksOfLimb(Vector3 a, Vector3 b, float from, float to)
    {
        if (from < 0.75f) return JoinedBlocks(a, b);
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(a, b) / 0.4f));
        return JoinedBlocks(a, b).Concat(Enumerable.Range(0, steps + 1).SelectMany(s => Ball(Vector3.Lerp(a, b, s / (float)steps), from + (to - from) * s / steps)));
    }

    static IEnumerable<Spot> Ball(Vector3 middle, float radius)
    {
        var (low, high) = (Cell.Of(middle - new Vector3(radius)), Cell.Of(middle + new Vector3(radius)));
        for (int x = low.X; x <= high.X; x++)
            for (int y = low.Y; y <= high.Y; y++)
                for (int z = low.Z; z <= high.Z; z++)
                    if (Vector3.DistanceSquared(new(x + 0.5f, y + 0.5f, z + 0.5f), middle) <= radius * radius) yield return (x, y, z);
    }

    static IEnumerable<Spot> JoinedBlocks(Vector3 a, Vector3 b)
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
