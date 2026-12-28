using System;

namespace Sylvaren.Core.Trees;

// what grows on the ground around a wild tree: a rough circle of the plants of the land, a few flowers inside
public static class Undergrowth
{
    const float DriftSize = 7, PatchSize = 4;
    const double Thickest = 0.4, Thinnest = 0.06, Bare = 0.2;
    const double CircleAt = 0.48, Uneven = 0.36, Gap = 0.3, CircleChance = 0.75;

    // far: 0 at the trunk, 1 at the edge
    public static bool HasFlower(int seed, int x, int z, double far)
    {
        if (far >= 1) return false;
        bool isInPatch = Smooth(seed, x / PatchSize, z / PatchSize, 1) > 0.45f;
        double chance = Thinnest + (Thickest - Thinnest) * (1 - far) * (1 - far);
        return Cell.Noise(seed, x, 0, z, 2) < chance * (isInPatch ? 1 : Bare);
    }

    // neighbours are mostly of one kind, as if they had spread
    public static int KindOf(int seed, int x, int z, int kinds) =>
        Math.Clamp((int)((Smooth(seed, x / DriftSize, z / DriftSize, 3) - 0.2f) / 0.6f * kinds + (Cell.Noise(seed, x, 0, z, 4) - 0.5f) * 1.2f), 0, kinds - 1);

    // drawn by an unsteady hand: never quite round, thick here, broken there
    public static bool IsOnCircle(int seed, int x, int z, int reach)
    {
        double blocks = Math.Sqrt(x * x + z * z);
        if (blocks == 0 || Along(8) < Gap) return false;
        double wide = 0.7 + 1.6 * Along(7);
        return Math.Abs(blocks - CircleOf(reach) * (1 + Uneven * (Along(6) - 0.5))) < wide && Cell.Noise(seed, x, 0, z, 5) < CircleChance;

        float Along(int salt) => Smooth(seed, (float)(x / blocks * 2.5), (float)(z / blocks * 2.5), salt);
    }

    public static double CircleOf(int reach) => Math.Max(5, reach * CircleAt);

    static float Smooth(int seed, float x, float z, int salt)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z);
        float a = x - i, b = z - j;
        (a, b) = (a * a * (3 - 2 * a), b * b * (3 - 2 * b));
        float Row(int k) => Cell.Noise(seed, i, 0, k, salt) * (1 - a) + Cell.Noise(seed, i + 1, 0, k, salt) * a;
        return Row(j) * (1 - b) + Row(j + 1) * b;
    }
}
