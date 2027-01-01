namespace Sylvaren.Core.Trees;

public static class Glade
{
    const double Opening = 0.6, Crown = 0.65, CrownFoot = 0.25;
    const int Gap = 4;
    const float Bays = 1.6f, Ragged = 8;

    public static bool IsOpen(int seed, int height, int x, int z)
    {
        double blocks = Math.Sqrt(x * x + z * z);
        if (blocks < 4 + height * 0.12) return true;
        double bay = 0.6 * Cell.Smooth(seed, (float)(x / blocks * Bays), (float)(z / blocks * Bays), 6) + 0.4 * Cell.Smooth(seed, x / Ragged, z / Ragged, 7);
        return blocks < (height * Opening + 6) * (0.25 + 1.15 * bay);
    }

    public static bool HasRoomFor(int seed, int height, IReadOnlyCollection<Spot> logs, IEnumerable<Spot> leaves)
    {
        if (logs.Any(log => IsOpen(seed, height, log.X, log.Z))) return false;
        var tree = logs.Concat(leaves).ToList();
        return tree.Max(block => block.Y) < height * CrownFoot || !tree.Any(block => IsUnderCrown(height, block.X, block.Z));
    }

    public static bool IsUnderCrown(int height, int x, int z) => Math.Sqrt(x * x + z * z) <= height * Crown + Gap;
}
