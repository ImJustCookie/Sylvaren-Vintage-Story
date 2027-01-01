namespace Sylvaren.Core.Trees;

public sealed class Overgrowth(int seed, int height, int reach)
{
    public const int GrassHeights = 6;
    const int FromAround = 2;

    const double Foot = 4, Crown = 0.5, LeastFar = 0.5, FarVaries = 0.8;
    const float Bays = 1.8f, Tuft = 3, Bed = 5.5f, Clump = 3.5f;
    const double Planted = 0.7, Thin = 0.3, Dense = 0.85, Companions = 0.25, Strays = 0.035;

    public static IEnumerable<string> Locals(int seed, IEnumerable<string> growing, IEnumerable<string> sown) =>
        growing.Except(sown).Order(StringComparer.Ordinal).Select((kind, i) => (kind, Luck: Cell.Noise(seed, i, 0, 0, 35))).OrderBy(one => one.Luck).Take(FromAround).Select(one => one.kind);

    public bool IsGrown(int x, int z) =>
        Cell.Noise(seed, x, 0, z, 20) < 2.2 * LifeAt(x, z) + 0.6 * (Cell.Smooth(seed, x / Tuft, z / Tuft, 21) - 0.6);

    // the first kinds come up more often
    public int? PlantAt(int x, int z, int kinds)
    {
        if (!IsGrown(x, z)) return null;
        if (Cell.Noise(seed, x, 0, z, 22) < Strays) return KindOf(x, z, 23);
        var (bedX, bedZ, far) = BedAt(x, z);
        if (Of(24) > Planted || Cell.Noise(seed, x, 0, z, 25) > (Thin + (Dense - Thin) * Of(26)) * (1 - far * far)) return null;
        return KindOf(bedX, bedZ, Cell.Noise(seed, x, 0, z, 27) < Companions ? 28 : 29);

        float Of(int salt) => Cell.Noise(seed, bedX, 0, bedZ, salt);
        int KindOf(int atX, int atZ, int salt) => Math.Min(kinds - 1, (int)(Math.Pow(Cell.Noise(seed, atX, 0, atZ, salt), 1.4) * kinds));
    }

    public int GrassAt(int x, int z)
    {
        double lush = 0.75 * Cell.Smooth(seed, x / Clump, z / Clump, 30) + 0.35 * LifeAt(x, z) + 0.25 * (Cell.Noise(seed, x, 0, z, 31) - 0.5);
        return Math.Clamp((int)(lush * GrassHeights), 0, GrassHeights - 1);
    }

    double LifeAt(int x, int z)
    {
        double blocks = Math.Sqrt(x * x + z * z);
        if (blocks < 1) return 1;
        double bay = Math.Clamp((Cell.Smooth(seed, (float)(x / blocks * Bays), (float)(z / blocks * Bays), 32) - 0.2) / 0.6, 0, 1);
        return Math.Max(-1, 1 - blocks / Math.Min(reach, (Foot + height * Crown) * (LeastFar + FarVaries * bay)));
    }

    (int X, int Z, double Far) BedAt(int x, int z)
    {
        var (near, far) = ((X: 0, Z: 0), double.MaxValue);
        var (i, j) = ((int)MathF.Floor(x / Bed), (int)MathF.Floor(z / Bed));
        for (int a = i - 1; a <= i + 1; a++)
            for (int b = j - 1; b <= j + 1; b++)
            {
                double away = Math.Sqrt(Math.Pow(a + Cell.Noise(seed, a, 0, b, 33) - x / Bed, 2) + Math.Pow(b + Cell.Noise(seed, a, 0, b, 34) - z / Bed, 2));
                if (away < far) (near, far) = ((a, b), away);
            }
        return (near.X, near.Z, Math.Min(1, far));
    }
}
