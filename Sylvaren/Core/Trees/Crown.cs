using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

// where the twigs of an old tree end: foliage in separate clouds all over a half dome
public sealed class Crown
{
    public const int TwigCount = 260;
    const int TipsPerCloud = 70;
    const float GoldenAngle = 2.39996f, Flat = 0.72f;

    readonly Random random;

    public Crown(Random random, Vector3 fork)
    {
        this.random = random;
        float height = Pick(0.84f, 0.88f);
        Wide = Pick(0.41f, 0.47f);
        int count = random.Next(24, 30);
        Turn = Pick(0, MathF.Tau);
        Middle = new(fork.X * 0.55f, fork.Y - Pick(0.02f, 0.06f), fork.Z * 0.55f);
        Tips = Spread(Clouds(count, height));
    }

    public float Wide { get; }

    public float Turn { get; }

    public Vector3 Middle { get; }

    // the most spread out first: a young tree only has the first ones
    public Vector3[] Tips { get; }

    float Pick(float from, float to) => from + (float)random.NextDouble() * (to - from);

    List<(Vector3 At, float Radius)> Clouds(int count, float height)
    {
        var dome = new Vector3(Wide, height - Middle.Y, Wide);
        var ways = new Vector3[count];
        var sizes = new (float Radius, float Out)[count];
        for (int i = 0; i < count; i++)
        {
            float up = 1 - 0.78f * i / (count - 1f), side = MathF.Sqrt(1 - up * up), angle = Turn + i * GoldenAngle + Pick(-0.3f, 0.3f);
            ways[i] = new(MathF.Cos(angle) * side, up, MathF.Sin(angle) * side);
            sizes[i] = i == 0 ? (0.15f, 0.93f) : (Pick(0.09f, 0.135f), Pick(0.93f, 1.05f));
        }
        for (int pass = 0; pass < 30; pass++) PushApart(ways, sizes, dome);
        return [.. ways.Zip(sizes, (way, size) => (Middle + way * dome * size.Out, size.Radius))];
    }

    // the first one stays at the top
    static void PushApart(Vector3[] ways, (float Radius, float Out)[] sizes, Vector3 dome)
    {
        for (int i = 1; i < ways.Length; i++)
            for (int k = 0; k < i; k++)
            {
                var apart = (ways[i] - ways[k]) * dome;
                float far = MathF.Max(0.001f, apart.Length()), overlap = 0.85f * (sizes[i].Radius + sizes[k].Radius) - far;
                if (overlap <= 0) continue;
                var push = apart / far * overlap * 0.2f / dome;
                ways[i] = OnDome(ways[i] + push);
                if (k > 0) ways[k] = OnDome(ways[k] - push);
            }
    }

    static Vector3 OnDome(Vector3 way) => Vector3.Normalize(way with { Y = MathF.Max(0.2f, way.Y) });

    Vector3[] Spread(List<(Vector3 At, float Radius)> clouds)
    {
        var free = new List<Vector3>();
        foreach (var (at, radius) in clouds)
            for (int i = 0; i < TipsPerCloud; i++)
            {
                float angle = Pick(0, MathF.Tau), side = MathF.Sqrt(Pick(0, 1));
                var tip = at + new Vector3(MathF.Cos(angle) * side, MathF.Sqrt(1 - side * side) * Flat - 0.18f, MathF.Sin(angle) * side) * radius;
                if (!clouds.Any(c => c.At != at && Inside(tip - c.At, c.Radius))) free.Add(tip);
            }

        // each one as far as possible from those before
        var tips = new Vector3[TwigCount];
        var gaps = new float[free.Count];
        Array.Fill(gaps, 1);
        int next = free.IndexOf(free.MaxBy(tip => tip.Y));
        for (int i = 0; i < tips.Length; i++)
        {
            tips[i] = free[next];
            for (int k = 0; k < gaps.Length; k++) gaps[k] = MathF.Min(gaps[k], Vector3.Distance(free[k], tips[i]));
            next = Array.IndexOf(gaps, gaps.Max());
        }
        return tips;
    }

    static bool Inside(Vector3 p, float radius) => (p with { Y = p.Y / Flat }).Length() / radius < 0.8f;
}
