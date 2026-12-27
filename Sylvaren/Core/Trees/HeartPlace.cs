using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// Width 1 to 4: an even one is centred up and right of its block
public sealed record HeartPlace((int X, int Y, int Z) At, (int X, int Y, int Z) Side, int Width)
{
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
        var some = new HeartSearch(wood, leaves).Places().GroupBy(found => found.Place.Side).SelectMany(side => BestFirst(side).Take(8));
        return [.. BestFirst(some).Select(found => found.Place)];
    }

    // where the heart of this tree will be once a giant: it had better face that way all its life
    public static (int X, int Y, int Z) FacingOf(Skeleton tree)
    {
        var giant = new Wood(tree, Wood.FullHeight);
        return Find(giant, new Leaves(giant))[0].Side;
    }

    // on that side first, where there is enough bark for its size
    public static IEnumerable<HeartPlace> Facing((int X, int Y, int Z) side, Wood wood, Leaves leaves)
    {
        int least = wood.Height < 28 ? 1 : wood.Height < 54 ? 2 : 3;
        return Find(wood, leaves).OrderByDescending(place => place.Side == side && place.Width >= least);
    }

    static IEnumerable<(double Score, HeartPlace Place)> BestFirst(IEnumerable<(double Score, HeartPlace Place)> places) =>
        places.OrderByDescending(found => found.Score).ThenBy(found => (found.Place.At, found.Place.Side, found.Place.Width));
}
