using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// one side of a log, where a rune can be carved
public readonly record struct BarkFace((int X, int Y, int Z) At, int Side)
{
    // a log more or less in front is nearer than one beside
    const double Ahead = 0.3, OtherSide = 1000;

    // north, east, south, west
    public static IReadOnlyList<(int X, int Y, int Z)> Sides { get; } = [(0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0)];

    public (int X, int Y, int Z) Facing => Sides[Side];

    public (int X, int Y, int Z) Front => Cell.Beside(At, Facing);

    // the bark of a grown tree each of the old faces comes to, never two to the same
    public static IReadOnlyList<BarkFace> Carry(IReadOnlyList<BarkFace> old, IReadOnlyCollection<BarkFace> bark)
    {
        var free = bark.ToHashSet();
        var carried = old.ToArray();
        // what can stay does
        var moving = Enumerable.Range(0, carried.Length).Where(i => !free.Remove(carried[i])).ToList();
        foreach (int i in moving)
        {
            if (free.Count == 0) break;
            var from = carried[i];
            carried[i] = free.MinBy(face => (Far(from, face), face.At, face.Side));
            free.Remove(carried[i]);
        }
        return carried;
    }

    static double Far(BarkFace from, BarkFace to)
    {
        var (x, y, z) = (to.At.X - from.At.X, to.At.Y - from.At.Y, to.At.Z - from.At.Z);
        double ahead = x * from.Facing.X + z * from.Facing.Z, aside = x * from.Facing.Z - z * from.Facing.X;
        return aside * aside + y * y + Ahead * ahead * ahead + (from.Side == to.Side ? 0 : OtherSide);
    }
}
