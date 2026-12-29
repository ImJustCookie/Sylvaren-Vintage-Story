using System.Numerics;

namespace Sylvaren.Core.Trees;

public static class Cell
{
    public static IReadOnlyList<(int X, int Y, int Z)> Sides { get; } = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];

    public static (int X, int Y, int Z) Of(Vector3 at) => ((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y), (int)MathF.Floor(at.Z));

    public static (int X, int Y, int Z) Beside((int X, int Y, int Z) cell, (int X, int Y, int Z) side) => (cell.X + side.X, cell.Y + side.Y, cell.Z + side.Z);

    public static IEnumerable<(int X, int Y, int Z)> Around((int X, int Y, int Z) cell) => Sides.Select(side => Beside(cell, side));

    public static HashSet<(int X, int Y, int Z)> Reached(IEnumerable<(int X, int Y, int Z)> from, Func<(int X, int Y, int Z), bool> goesOn)
    {
        var reached = new HashSet<(int X, int Y, int Z)>(from);
        var next = new Queue<(int X, int Y, int Z)>(reached);
        while (next.TryDequeue(out var cell))
            foreach (var near in Around(cell))
                if (!reached.Contains(near) && goesOn(near))
                {
                    reached.Add(near);
                    next.Enqueue(near);
                }
        return reached;
    }

    // 0 to 1, always the same for the same numbers
    public static float Noise(int seed, int x, int y, int z, int salt)
    {
        unchecked
        {
            uint h = (uint)(seed * 73856093 ^ x * 19349663 ^ y * 83492791 ^ z * 1640531527 ^ salt * 961748941);
            h ^= h >> 15;
            h *= 2246822519;
            h ^= h >> 13;
            h *= 3266489917;
            h ^= h >> 16;
            return h / (float)uint.MaxValue;
        }
    }

    // the same, from one patch to the next
    public static float Smooth(int seed, float x, float z, int salt)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z);
        float a = x - i, b = z - j;
        (a, b) = (a * a * (3 - 2 * a), b * b * (3 - 2 * b));
        float Row(int k) => Noise(seed, i, 0, k, salt) * (1 - a) + Noise(seed, i + 1, 0, k, salt) * a;
        return Row(j) * (1 - b) + Row(j + 1) * b;
    }
}
