using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// Width 1 to 4: an even one is centred up and right of its block
public sealed record HeartPlace((int X, int Y, int Z) At, (int X, int Y, int Z) Side, int Width)
{
    // a hand has to touch its lowest blocks from the ground
    public static int ReachAt(float height) => height < 54 ? 3 : 5;

    // a player stands two blocks in front, and the ground stays under it
    public bool IsInReach(float height, Func<int, int, int?> ground) =>
        ground(At.X + 2 * Side.X, At.Z + 2 * Side.Z) is { } floor && Lowest - floor <= ReachAt(height)
        && Blocks.All(at => new[] { 0, 1, 2 }.All(far => ground(at.X + far * Side.X, at.Z + far * Side.Z) is not { } under || at.Y > under));

    // in front of it, over the ground a player stands on
    public bool IsBefore(int x, int z)
    {
        int ahead = (x - At.X) * Side.X + (z - At.Z) * Side.Z;
        return ahead is > 0 and <= 3 && Blocks.Any(at => Math.Abs((x - at.X) * Side.Z - (z - at.Z) * Side.X) <= 1);
    }

    // close, square to it and at its height, or an arm would miss it: y is under the feet
    public bool IsFacedFrom(double x, double y, double z)
    {
        double fromX = x - At.X - 0.5, fromZ = z - At.Z - 0.5, ahead = fromX * Side.X + fromZ * Side.Z - 0.5;
        double aside = fromX * Side.Z - fromZ * Side.X - (Width % 2 == 0 ? 0.5 : 0);
        return Lowest - y <= 1.5 && Lowest + Width - y >= 1 && ahead is > 0 and <= 2.5 && Math.Abs(aside) <= 0.2 + 0.2 * Width;
    }

    public int Lowest => Blocks.Min(block => block.Y);

    public IEnumerable<(int X, int Y, int Z)> Blocks
    {
        get
        {
            int first = Width < 3 ? 0 : -1;
            return from up in Enumerable.Range(first, Width)
                   from right in Enumerable.Range(first, Width)
                   select (At.X + Side.Z * right, At.Y + up, At.Z - Side.X * right);
        }
    }

    // when a house stands against its own: the best first, some on every side
    public static IReadOnlyList<HeartPlace> Find(Wood wood, Leaves leaves)
    {
        var some = new HeartSearch(wood, leaves).Places().GroupBy(found => found.Place.Side).SelectMany(side => BestFirst(side).Take(24));
        return [.. BestFirst(some).Select(found => found.Place)];
    }

    static IEnumerable<(double Score, HeartPlace Place)> BestFirst(IEnumerable<(double Score, HeartPlace Place)> places) =>
        places.OrderByDescending(found => found.Score).ThenBy(found => (found.Place.At, found.Place.Side, found.Place.Width));
}
