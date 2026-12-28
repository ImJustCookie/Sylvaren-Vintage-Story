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

    // the best first, some on every side: a house may stand against one
    public static IReadOnlyList<HeartPlace> Find(Wood wood, Leaves leaves)
    {
        var some = new HeartSearch(wood, leaves).Places().GroupBy(found => found.Place.Side).SelectMany(side => BestFirst(side).Take(24));
        return [.. BestFirst(some).Select(found => found.Place)];
    }

    // the side with room for its heart at most sizes, the giant's first: it had better face that way all its life
    public static (int X, int Y, int Z) FacingOf(Skeleton tree)
    {
        var sides = Growth.Heights.Where(height => height >= 28).Reverse().Select(height =>
        {
            var wood = new Wood(tree, height);
            return Find(wood, new Leaves(wood)).Where(place => place.Width >= LeastAt(height)).Select(place => place.Side).Distinct().ToList();
        }).ToList();
        return sides.SelectMany(side => side).GroupBy(side => side).OrderByDescending(side => side.Count()).First().Key;
    }

    internal static int LeastAt(float height) => height < 28 ? 1 : height < 54 ? 2 : height < Wood.FullHeight ? 3 : 4;

    // on that side first, where there is enough bark for its size
    public static IEnumerable<HeartPlace> Facing((int X, int Y, int Z) side, Wood wood, Leaves leaves) =>
        Find(wood, leaves).OrderByDescending(place => place.Width >= LeastAt(wood.Height)).ThenByDescending(place => place.Side == side && place.Width >= Math.Min(3, LeastAt(wood.Height)));

    static IEnumerable<(double Score, HeartPlace Place)> BestFirst(IEnumerable<(double Score, HeartPlace Place)> places) =>
        places.OrderByDescending(found => found.Score).ThenBy(found => (found.Place.At, found.Place.Side, found.Place.Width));
}
