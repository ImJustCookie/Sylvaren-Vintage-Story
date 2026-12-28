using System;

namespace Sylvaren.Core.Trees;

// the ground a dead tree leaves: bare at the trunk, as before further out, in patches
public static class Barren
{
    const float Nearest = 0.65f, Uneven = 0.7f, Patchy = 0.35f, Fingers = 3.2f, PoorestTo = 0.5f, PoorTo = 0.95f;
    const float PlantsAtTrunk = 1.1f, PlantsAtEdge = 0.2f;

    // the wild soils, poorest first: what is richer was brought by a player
    static readonly string[] soils = ["verylow", "low", "medium"];

    public static string SoilAt(int seed, int x, int z, int reach, string soil)
    {
        float far = Far(seed, x, z, reach);
        int most = far < PoorestTo ? 0 : far < PoorTo ? 1 : 2;
        int now = Array.IndexOf(soils, soil);
        return now > most ? soils[most] : soil;
    }

    public static bool Kills(int seed, int x, int z, int reach) =>
        Far(seed, x, z, reach) is < 1 and var far && Cell.Noise(seed, x, 0, z, 12) < PlantsAtTrunk + (PlantsAtEdge - PlantsAtTrunk) * far;

    // 0 at the trunk, 1 at the edge: it runs out in fingers
    static float Far(int seed, int x, int z, int reach)
    {
        float blocks = MathF.Sqrt(x * x + z * z);
        if (blocks == 0) return 0;
        if (blocks >= reach) return 1;
        float finger = Cell.Smooth(seed, x / blocks * Fingers, z / blocks * Fingers, 11), patch = Cell.Smooth(seed, x / 4f, z / 4f, 13);
        return blocks / reach * (Nearest + Uneven * finger + Patchy * patch);
    }
}
