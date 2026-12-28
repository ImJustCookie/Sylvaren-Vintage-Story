using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// flat bark as wide as the heart of a tree this size, above the ground in front of it
static class HeartRoom
{
    const int Clear = 3;

    public static HeartPlace? Make(HashSet<(int X, int Y, int Z)> logs, Wood wood, Func<int, int, int?> floor)
    {
        int width = HeartPlace.LeastAt(wood.Height);
        var places = from log in logs.Where(log => log.Y <= Footing.Highest + HeartPlace.ReachAt(wood.Height)).Order()
                     from side in Cell.Sides.Where(side => side.Y == 0)
                     let place = new HeartPlace(log, side, width)
                     where place.IsInReach(wood.Height, floor)
                     let missing = Missing(place)
                     where missing != null
                     select (Place: place, Logs: missing);
        // in the middle of the trunk when it can
        var best = places.OrderBy(found => found.Logs.Count + 0.1 * Aside(found.Place)).FirstOrDefault();
        logs.UnionWith(best.Logs ?? []);
        return best.Place;

        List<(int X, int Y, int Z)>? Missing(HeartPlace place)
        {
            var missing = new List<(int X, int Y, int Z)>();
            foreach (var at in place.Blocks)
            {
                var ahead = at;
                for (int far = 1; far <= Clear; far++)
                {
                    ahead = Cell.Beside(ahead, place.Side);
                    if (logs.Contains(ahead) || wood.Twigs.Contains(ahead)) return null;
                }
                if (logs.Contains(at)) continue;
                if (!logs.Contains((at.X - place.Side.X, at.Y, at.Z - place.Side.Z))) return null;
                missing.Add(at);
            }
            return missing;
        }
    }

    static double Aside(HeartPlace place) => Math.Abs(place.Blocks.Average(at => place.Side.X == 0 ? at.X : at.Z));
}
