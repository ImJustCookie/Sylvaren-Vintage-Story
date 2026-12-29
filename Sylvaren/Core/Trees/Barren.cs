namespace Sylvaren.Core.Trees;

public static class Barren
{
    public const int MostGrass = 7;

    const float Nearest = 0.65f, Uneven = 0.7f, Patchy = 0.35f, Fingers = 3.2f;
    const float BareTo = 0.3f, Mixed = 0.14f;

    public static bool IsWildSoil(string soil) => soil is "verylow" or "low" or "medium";

    public static int? GrassLeftAt(int seed, int x, int z, int reach)
    {
        float far = ShareOfReach(seed, x, z, reach);
        if (far >= 1) return null;
        far += Mixed * (Cell.Noise(seed, x, 1, z, 12) - 0.5f);
        return Math.Clamp((int)((far - BareTo) / (1 - BareTo) * (MostGrass + 1)), 0, MostGrass);
    }

    public static bool KillsPlantAt(int seed, int x, int z, int grass) => Cell.Noise(seed, x, 0, z, 12) < 1.4f - 1.2f * grass / MostGrass;

    static float ShareOfReach(int seed, int x, int z, int reach)
    {
        float blocks = MathF.Sqrt(x * x + z * z);
        if (blocks == 0) return 0;
        if (blocks >= reach) return 1;
        float finger = Cell.Smooth(seed, x / blocks * Fingers, z / blocks * Fingers, 11), patch = Cell.Smooth(seed, x / 4f, z / 4f, 13);
        return blocks / reach * (Nearest + Uneven * finger + Patchy * patch);
    }
}
