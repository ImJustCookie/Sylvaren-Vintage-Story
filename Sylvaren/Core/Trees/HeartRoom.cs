namespace Sylvaren.Core.Trees;

static class HeartRoom
{
    const int ClearInFront = 3, DeepestHole = 3;
    const double PerBlockAside = 3, PerBlockTooHigh = 1.5, PerBlockTooLow = 2.5, GainPerWidth = 1.5, PerBlockOfHillAhead = 0.6, NoRoom = 60;

    static readonly Spot[] sides = [.. Cell.Sides.Where(side => side.Y == 0)];

    public static Spot BestSide(Skeleton tree, Func<int, int, int?> ground)
    {
        var feet = Growth.Heights.Select(height => (Height: height, Trunk: Wood.OnlyFoot(tree, height))).ToList();
        return sides.MinBy(side => feet.Sum(foot => BestPlace(foot.Trunk.Logs, foot.Trunk.Twigs, foot.Height, side, ground)?.Cost ?? NoRoom));
    }

    public static HeartPlace? FlattenBark(HashSet<Spot> logs, IReadOnlySet<Spot> twigs, float height, Spot side, Func<int, int, int?> ground)
    {
        var best = BestPlace(logs, twigs, height, side, ground)
            ?? sides.Select(other => BestPlace(logs, twigs, height, other, ground)).Where(found => found != null).MinBy(found => found!.Value.Cost);
        if (best is not { } found) return null;
        foreach (var at in found.Place.Blocks)
            for (var log = at; logs.Add(log);) log = (log.X - found.Place.Side.X, log.Y, log.Z - found.Place.Side.Z);
        return found.Place;
    }

    static (HeartPlace Place, double Cost)? BestPlace(IReadOnlySet<Spot> logs, IReadOnlySet<Spot> twigs, float height, Spot side, Func<int, int, int?> ground)
    {
        var bark = new Dictionary<(int Right, int Y), int>();
        foreach (var log in logs)
        {
            if (log.Y > Footing.HighestRoot + HeartPlace.HighestInReach(height) + 4) continue;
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
            if (front - back > (height < 28 ? 0 : DeepestHole)) return null;
            var place = new HeartPlace((front * side.X + right * side.Z, y, front * side.Z - right * side.X), side, width);
            if (!place.IsInReachOfAHand(height, ground) || place.Blocks.Any(IsHidden)) return null;

            int floor = ground(place.At.X + 2 * side.X, place.At.Z + 2 * side.Z)!.Value;
            int up2 = place.Lowest - floor - (height < 54 ? 2 : 3);
            double aside = Math.Abs(right + first + (width - 1) / 2.0 - Enumerable.Range(y + first, width).Average(row => middles[row]));
            int hill = Math.Max(0, (ground(place.At.X + 6 * side.X, place.At.Z + 6 * side.Z) ?? floor) - floor);
            return (place, front * width * width - sum + PerBlockAside * aside + (up2 > 0 ? PerBlockTooHigh * up2 : -PerBlockTooLow * up2) + PerBlockOfHillAhead * hill - GainPerWidth * width);
        }

        bool IsHidden(Spot at) => Enumerable.Range(1, ClearInFront).Any(far => twigs.Contains((at.X + far * side.X, at.Y, at.Z + far * side.Z)));
    }

    static int[] WidthsAt(float height) => height < 18 ? [1] : height < 28 ? [1, 2] : height < 40 ? [2] : height < 54 ? [2, 3] : height < Wood.FullHeight ? [3] : [4];
}
