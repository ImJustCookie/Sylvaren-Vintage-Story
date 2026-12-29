namespace Sylvaren.Core.Trees;

public static class Glade
{
    const double Crown = 0.6, CrownFoot = 0.25;
    const float Bays = 1.6f, Ragged = 8;

    public static bool IsOpen(int seed, int height, int x, int z)
    {
        double blocks = Math.Sqrt(x * x + z * z);
        if (blocks < 4 + height * 0.12) return true;
        double bay = 0.6 * Cell.Smooth(seed, (float)(x / blocks * Bays), (float)(z / blocks * Bays), 6) + 0.4 * Cell.Smooth(seed, x / Ragged, z / Ragged, 7);
        return blocks < (height * Crown + 6) * (0.25 + 1.15 * bay);
    }

    public static bool HasRoomFor(int seed, int height, IReadOnlyCollection<Spot> tree) =>
        !tree.Any(log => IsOpen(seed, height, log.X, log.Z)) && (tree.Max(log => log.Y) < height * CrownFoot || !tree.Any(log => IsUnderCrown(height, log.X, log.Z)));

    public static bool IsUnderCrown(int height, int x, int z) => x * x + z * z <= height * Crown * height * Crown;
}
