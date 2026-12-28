using System;

namespace Sylvaren.Core.Trees;

// the ground a dead tree leaves: bare at the trunk, as before further out, in patches
public static class Barren
{
    const float Uneven = 0.5f, PoorestTo = 0.5f, PoorTo = 0.95f;
    const float PlantsAtTrunk = 1.1f, PlantsAtEdge = 0.2f;

    // the wild soils, poorest first: what is richer was brought by a player
    static readonly string[] soils = ["verylow", "low", "medium"];

    public static int Reach(int height) => 5 + height / 4;

    public static string SoilAt(int seed, int x, int z, int reach, string soil)
    {
        float far = Far(seed, x, z, reach);
        int most = far < PoorestTo ? 0 : far < PoorTo ? 1 : 2;
        int now = Array.IndexOf(soils, soil);
        return now > most ? soils[most] : soil;
    }

    public static bool Kills(int seed, int x, int z, int reach) =>
        Far(seed, x, z, reach) is < 1 and var far && Cell.Noise(seed, x, 0, z, 12) < PlantsAtTrunk + (PlantsAtEdge - PlantsAtTrunk) * far;

    // 0 at the trunk, 1 at a ragged edge
    static float Far(int seed, int x, int z, int reach) =>
        MathF.Sqrt(x * x + z * z) / reach * (1 + Uneven * Cell.Noise(seed, x / 3, 0, z / 3, 11));
}
