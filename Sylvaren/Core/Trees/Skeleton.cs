using System;
using System.Collections.Generic;
using System.Numerics;

namespace Sylvaren.Core.Trees;

public sealed record Joint(Vector3 At, Vector3 Along, int Parent);

// an old magic tree, 1 high, its foot at 0
public sealed class Skeleton
{
    public const int TrunkSteps = 24;

    readonly Random random;
    readonly List<Joint> joints = [];
    readonly Vector3[][] roots;

    public Skeleton(int seed)
    {
        random = new Random(seed);
        Trunk();
        roots = Roots(random.Next(6, 9));
    }

    public IReadOnlyList<Joint> Joints => joints;

    public IReadOnlyList<Vector3[]> RootPaths => roots;

    // where the trunk parts into limbs
    public Vector3 Fork => joints[TrunkSteps].At;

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
