using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// the bark grows flat around the heart, in the middle of the trunk, on the side it keeps all its life
static class HeartRoom
{
    const int Clear = 3, DeepestHole = 3;
    const double Aside = 3, TooHigh = 1.5, TooLow = 2.5, Bigger = 1.5, Uphill = 0.6, NoRoom = 60;

    static readonly (int X, int Y, int Z)[] sides = [.. Cell.Sides.Where(side => side.Y == 0)];

    public static (int X, int Y, int Z) SideOf(Skeleton tree, Func<int, int, int?> ground)
    {
        var feet = Growth.Heights.Select(height => (Height: height, Trunk: Wood.FootOf(tree, height))).ToList();
        return sides.MinBy(side => feet.Sum(foot => Best(foot.Trunk.Logs, foot.Trunk.Twigs, foot.Height, side, ground)?.Cost ?? NoRoom));
    }

    // null when there is no room at all
    public static HeartPlace? Make(HashSet<(int X, int Y, int Z)> logs, IReadOnlySet<(int X, int Y, int Z)> twigs, float height, (int X, int Y, int Z) side, Func<int, int, int?> ground)
    {
        var best = Best(logs, twigs, height, side, ground)
            ?? sides.Select(other => Best(logs, twigs, height, other, ground)).Where(found => found != null).MinBy(found => found!.Value.Cost);
        if (best is not { } found) return null;
        foreach (var at in found.Place.Blocks)
            for (var log = at; logs.Add(log);) log = (log.X - found.Place.Side.X, log.Y, log.Z - found.Place.Side.Z);
        return found.Place;
    }

    static (HeartPlace Place, double Cost)? Best(IReadOnlySet<(int X, int Y, int Z)> logs, IReadOnlySet<(int X, int Y, int Z)> twigs, float height, (int X, int Y, int Z) side, Func<int, int, int?> ground)
    {
        // the trunk seen from that side: how far each block of it comes
        var bark = new Dictionary<(int Right, int Y), int>();
        foreach (var log in logs)
        {
            if (log.Y > Footing.Highest + HeartPlace.ReachAt(height) + 4) continue;
            var spot = (log.X * side.Z - log.Z * side.X, log.Y);
            int far = log.X * side.X + log.Z * side.Z;
            bark[spot] = bark.TryGetValue(spot, out int known) ? Math.Max(known, far) : far;
        }
        var middles = bark.Keys.GroupBy(spot => spot.Y).ToDictionary(row => row.Key, row => (row.Min(spot => spot.Right) + row.Max(spot => spot.Right)) / 2.0);

        (HeartPlace Place, double Cost)? best = null;
        foreach (int width in WidthsAt(height))
            foreach (var (right, y) in bark.Keys)
                if (CostOf(right, y, width) is { } found && (best == null || (found.Cost, found.Place.At).CompareTo((best.Value.Cost, best.Value.Place.At)) < 0)) best = found;
        return best;

        (HeartPlace Place, double Cost)? CostOf(int right, int y, int width)
        {
            int first = width < 3 ? 0 : -1, front = int.MinValue, back = int.MaxValue, sum = 0;
            for (int up = first; up < first + width; up++)
                for (int along = first; along < first + width; along++)
                {
                    if (!bark.TryGetValue((right + along, y + up), out int far)) return null;
                    (front, back, sum) = (Math.Max(front, far), Math.Min(back, far), sum + far);
                }
            // a young trunk stays as it is
            if (front - back > (height < 28 ? 0 : DeepestHole)) return null;
            var place = new HeartPlace((front * side.X + right * side.Z, y, front * side.Z - right * side.X), side, width);
            if (!place.IsInReach(height, ground) || place.Blocks.Any(IsHidden)) return null;

            int floor = ground(place.At.X + 2 * side.X, place.At.Z + 2 * side.Z)!.Value;
            int up2 = place.Lowest - floor - (height < 54 ? 2 : 3);
            double aside = Math.Abs(right + first + (width - 1) / 2.0 - Enumerable.Range(y + first, width).Average(row => middles[row]));
            // looking at a hill, nobody would see it
            int hill = Math.Max(0, (ground(place.At.X + 6 * side.X, place.At.Z + 6 * side.Z) ?? floor) - floor);
            return (place, front * width * width - sum + Aside * aside + (up2 > 0 ? TooHigh * up2 : -TooLow * up2) + Uphill * hill - Bigger * width);
        }

        bool IsHidden((int X, int Y, int Z) at) => Enumerable.Range(1, Clear).Any(far => twigs.Contains((at.X + far * side.X, at.Y, at.Z + far * side.Z)));
    }

    // two by two on a young trunk as wide, three by three when an older one has the bark
    static int[] WidthsAt(float height) => height < 18 ? [1] : height < 28 ? [1, 2] : height < 40 ? [2] : height < 54 ? [2, 3] : height < Wood.FullHeight ? [3] : [4];
}
