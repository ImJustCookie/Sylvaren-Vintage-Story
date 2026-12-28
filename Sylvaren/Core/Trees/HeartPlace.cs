using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// Width 1 to 4: an even one is centred up and right of its block
public sealed record HeartPlace((int X, int Y, int Z) At, (int X, int Y, int Z) Side, int Width)
{
    // a hand has to touch its lowest blocks from the ground
    public static int ReachAt(float height) => height < 54 ? 3 : 5;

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

    static int LeastAt(float height) => height < 28 ? 1 : height < 54 ? 2 : height < Wood.FullHeight ? 3 : 4;

    // on that side first, where there is enough bark for its size
    public static IEnumerable<HeartPlace> Facing((int X, int Y, int Z) side, Wood wood, Leaves leaves) =>
        Find(wood, leaves).OrderByDescending(place => place.Side == side && place.Width >= Math.Min(3, LeastAt(wood.Height)));

    static IEnumerable<(double Score, HeartPlace Place)> BestFirst(IEnumerable<(double Score, HeartPlace Place)> places) =>
        places.OrderByDescending(found => found.Score).ThenBy(found => (found.Place.At, found.Place.Side, found.Place.Width));
}
