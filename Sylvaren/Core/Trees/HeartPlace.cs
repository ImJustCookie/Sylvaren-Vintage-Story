using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// Width 1 to 3: at the block itself, up and right of it, or all around it
public sealed record HeartPlace((int X, int Y, int Z) At, (int X, int Y, int Z) Side, int Width)
{
    public IEnumerable<(int X, int Y, int Z)> Blocks
    {
        get
        {
            int first = Width == 3 ? -1 : 0;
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

    static IEnumerable<(double Score, HeartPlace Place)> BestFirst(IEnumerable<(double Score, HeartPlace Place)> places) =>
        places.OrderByDescending(found => found.Score).ThenBy(found => (found.Place.At, found.Place.Side, found.Place.Width));
}
