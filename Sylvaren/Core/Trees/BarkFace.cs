namespace Sylvaren.Core.Trees;

public readonly record struct BarkFace(Spot At, int Side)
{
    const double WeightAhead = 0.3, CostOfOtherSide = 1000;

    public static IReadOnlyList<Spot> Sides { get; } = [(0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0)];

    public Spot Facing => Sides[Side];

    public Spot Front => Cell.Beside(At, Facing);

    public static IReadOnlyList<BarkFace> OnNewBark(IReadOnlyList<BarkFace> old, IReadOnlyCollection<BarkFace> bark)
    {
        var free = bark.ToHashSet();
        var carried = old.ToArray();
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
        return aside * aside + y * y + WeightAhead * ahead * ahead + (from.Side == to.Side ? 0 : CostOfOtherSide);
    }
}
