using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

public sealed record Joint(Vector3 At, Vector3 Along, int Parent);

// an old magic tree, 1 high, its foot at 0
public sealed class Skeleton
{
    public const int TrunkSteps = 24;

    readonly Random random;
    readonly List<Joint> joints = [];
    readonly (int First, int Last)[] twigs = new (int, int)[Crown.TwigCount];
    readonly Vector3[][] roots;

    public Skeleton(int seed)
    {
        Seed = seed;
        random = new Random(seed);
        Trunk();
        Stout = Pick(0.9f, 1.15f);
        var crown = new Crown(random, Fork);
        Wide = crown.Wide;
        Limbs(crown);
        roots = Roots(random.Next(6, 9));
    }

    public int Seed { get; }

    public IReadOnlyList<Joint> Joints => joints;

    public IReadOnlyList<(int First, int Last)> Twigs => twigs;

    public IReadOnlyList<Vector3[]> RootPaths => roots;

    // where the trunk parts into limbs
    public Vector3 Fork => joints[TrunkSteps].At;

    public float Wide { get; }

    public float Stout { get; }

    float Pick(float from, float to) => from + (float)random.NextDouble() * (to - from);

    int Grow(Vector3 at, int parent)
    {
        joints.Add(new Joint(at, parent < 0 ? Vector3.UnitY : Vector3.Normalize(at - joints[parent].At), parent));
        return joints.Count - 1;
    }

    // leans in an S, like a bonsai
    void Trunk()
    {
        float facing = Pick(0, MathF.Tau), sway = Pick(0.04f, 0.11f), wave = Pick(0.70f, 0.92f), lean = Pick(0.01f, 0.09f), twist = Pick(0.02f, 0.05f);
        float fork = Pick(0.24f, 0.32f);
        Vector3 along = new(MathF.Cos(facing), 0, MathF.Sin(facing)), across = new(-along.Z, 0, along.X);
        for (int i = 0; i <= TrunkSteps; i++)
        {
            float t = i / (float)TrunkSteps;
            float bend = lean * t + sway * (MathF.Cos(MathF.Tau * wave * t) - 1) * 0.62f + sway * 1.1f * t * t;
            Grow(along * bend + across * (twist * MathF.Sin(MathF.PI * 1.5f * t)) + Vector3.UnitY * (fork * t), i - 1);
        }
    }

    // each limb takes its side of the crown, the lowest ones leave the trunk first
    void Limbs(Crown crown)
    {
        var tips = crown.Tips;
        int count = random.Next(4, 6);
        int SideOf(Vector3 tip) => (int)((MathF.Atan2(tip.Z - crown.Middle.Z, tip.X - crown.Middle.X) + crown.Turn + MathF.Tau) / MathF.Tau * count) % count;
        int[][] sides = [.. Enumerable.Range(0, tips.Length).GroupBy(i => SideOf(tips[i])).Select(side => side.ToArray()).OrderByDescending(side => side.Average(i => tips[i].Y))];
        for (int i = 0; i < sides.Length; i++) Split(TrunkSteps - i * 2 - (i > 1 ? 1 : 0), sides[i], tips);
    }

    // parts in two until one twig is left
    void Split(int foot, int[] bears, Vector3[] tips)
    {
        if (bears is [int twig])
        {
            int first = joints.Count;
            twigs[twig] = (first, Bend(foot, tips[twig], true));
            return;
        }
        var start = joints[foot].At;
        var middle = bears.Aggregate(Vector3.Zero, (sum, i) => sum + tips[i]) / bears.Length;
        // the branch stays under its leaves
        middle.Y -= 0.22f * Vector3.Distance(start, middle);
        int fork = Bend(foot, Vector3.Lerp(start, middle, Pick(0.34f, 0.50f)), false);

        // cut at the widest gap along the longest way across
        var one = tips[bears.MaxBy(i => Vector3.Distance(tips[i], middle))];
        var axis = one - tips[bears.MaxBy(i => Vector3.Distance(tips[i], one))];
        int[] row = [.. bears.OrderBy(i => Vector3.Dot(tips[i], axis))];
        int cut = Enumerable.Range(1, row.Length - 1).Where(i => i >= row.Length * 0.25f && i <= row.Length * 0.75f).DefaultIfEmpty(1)
            .MaxBy(i => Vector3.Dot(tips[row[i]] - tips[row[i - 1]], axis));
        Split(fork, row[..cut], tips);
        Split(fork, row[cut..], tips);
    }

    // a curved branch, a twig turns up at its end
    int Bend(int foot, Vector3 end, bool twig)
    {
        var start = joints[foot].At;
        var span = end - start;
        float length = span.Length();
        var way = span / length;
        var side = Vector3.Cross(way, new Vector3(Pick(-1, 1), Pick(-1, 1), Pick(-1, 1))) * length * 0.22f;
        var leave = start + (joints[foot].Along * 0.5f + way * 0.5f) * length * 0.36f + side;
        var arrive = end - (twig ? Vector3.Normalize(way + Vector3.UnitY * 0.5f) : way) * length * 0.33f - side * 0.8f;
        int steps = Math.Max(3, (int)(length * 60)), last = foot;
        for (int s = 1; s <= steps; s++)
        {
            float t = s / (float)steps, u = 1 - t;
            last = Grow(u * u * u * start + 3 * u * u * t * leave + 3 * u * t * t * arrive + t * t * t * end, last);
        }
        return last;
    }

    Vector3[][] Roots(int count)
    {
        var paths = new Vector3[count][];
        for (int i = 0; i < count; i++)
        {
            float angle = i * MathF.Tau / count + Pick(-0.25f, 0.25f), far = Pick(0.13f, 0.25f), curl = Pick(-0.9f, 0.9f);
            paths[i] = new Vector3[10];
            for (int s = 0; s < 10; s++)
            {
                float t = s / 9f, turned = angle + curl * t;
                float up = 0.075f * MathF.Pow(1 - t, 3) + 0.014f * MathF.Sin(MathF.PI * t) - 0.014f * t;
                paths[i][s] = new(MathF.Cos(turned) * far * t, up, MathF.Sin(turned) * far * t);
            }
        }
        return paths;
    }
}
