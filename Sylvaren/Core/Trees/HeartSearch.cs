using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// every flat place on the bark, with a score: big, centred, easy to see
sealed class HeartSearch(Wood wood, Leaves leaves)
{
    const int Widest = 6;
    const double EyeHeight = 1.7;

    public IEnumerable<(double Score, HeartPlace Place)> Places() =>
        from log in wood.Logs
        where log.Y >= 1 && log.Y <= Highest
        from side in Cell.Sides
        where side.Y == 0 && IsBark(log, side, 0, 0)
        from found in At(log, side)
        where found.Place.Lowest <= HeartPlace.ReachAt(wood.Height)
        select (found.Score - 2 * Math.Max(0, found.Place.Lowest - (wood.Height < 54 ? 2 : 4)), found.Place);

    int Highest => wood.Height < 28 ? 2 : HeartPlace.ReachAt(wood.Height) + 1;

    IEnumerable<(double Score, HeartPlace Place)> At((int X, int Y, int Z) log, (int X, int Y, int Z) side)
    {
        double score = Seen(log, side) - 0.05 * Math.Abs(log.Y - 2.5);
        yield return (score - 0.3 * Math.Abs(OffCentre(0)), new(log, side, 1));

        var two = new HeartPlace(log, side, 2);
        int width = Math.Min(WidthAt(0), WidthAt(1));
        if ((width == 2 || width >= 4) && AllBark(two) && (wood.Height >= 28 || IsSquare(log, side)))
            yield return (score + 0.5 - 0.15 * (Math.Abs(OffCentre(0) + 1) + Math.Abs(OffCentre(1) + 1)), two);

        var three = new HeartPlace(log, side, 3);
        if (wood.Height >= 40 && log.Y >= 2 && AllBark(three))
            yield return (score + 2 - 0.1 * (Math.Abs(OffCentre(-1)) + Math.Abs(OffCentre(0)) + Math.Abs(OffCentre(1))), three);

        var four = new HeartPlace(log, side, 4);
        if (wood.Height >= Wood.FullHeight && log.Y >= 2 && AllBark(four))
            yield return (score + 5 - 0.1 * Enumerable.Range(-1, 4).Sum(up => Math.Abs(OffCentre(up) + 1)), four);

        int Run(int step, int up) => Enumerable.Range(1, Widest).TakeWhile(n => IsBark(log, side, n * step, up)).Count();
        int OffCentre(int up) => Run(-1, up) - Run(1, up);
        int WidthAt(int up) => IsBark(log, side, 0, up) ? Run(-1, up) + 1 + Run(1, up) : 0;
    }

    bool IsBark((int X, int Y, int Z) log, (int X, int Y, int Z) side, int right, int up) =>
        IsBark((log.X + side.Z * right, log.Y + up, log.Z - side.X * right), side);

    bool IsBark((int X, int Y, int Z) block, (int X, int Y, int Z) side) => wood.Logs.Contains(block) && !IsFull(Cell.Beside(block, side));

    bool AllBark(HeartPlace place) => place.Blocks.All(block => IsBark(block, place.Side));

    // a young trunk has to be two by two itself, from under the heart to above it
    bool IsSquare((int X, int Y, int Z) log, (int X, int Y, int Z) side)
    {
        for (int up = -1; up <= 2; up++)
            for (int right = 0; right <= 1; right++)
                for (int deep = 0; deep <= 1; deep++)
                    if (!wood.Logs.Contains((log.X + side.Z * right - side.X * deep, log.Y + up, log.Z - side.X * right - side.Z * deep))) return false;
        return true;
    }

    // from how many spots in front of it a player sees it, 0 to 1
    double Seen((int X, int Y, int Z) log, (int X, int Y, int Z) side)
    {
        double x = log.X + 0.5 + side.X * 0.55, y = log.Y + 0.5, z = log.Z + 0.5 + side.Z * 0.55, ahead = Math.Atan2(side.Z, side.X);
        int clear = 0, spots = 0;
        foreach (int far in (int[])[3, 7, 14, 24])
            for (int turn = -3; turn <= 3; turn++, spots++)
                if (IsClear((x + Math.Cos(ahead + turn * 0.35) * far, EyeHeight, z + Math.Sin(ahead + turn * 0.35) * far), (x, y, z), far)) clear++;
        return (double)clear / spots;
    }

    bool IsClear((double X, double Y, double Z) eye, (double X, double Y, double Z) heart, int far)
    {
        for (int step = 0; step < far * 4; step++)
        {
            double t = step / (far * 4.0);
            if (IsFull(((int)Math.Floor(eye.X + (heart.X - eye.X) * t), (int)Math.Floor(eye.Y + (heart.Y - eye.Y) * t), (int)Math.Floor(eye.Z + (heart.Z - eye.Z) * t)))) return false;
        }
        return true;
    }

    bool IsFull((int X, int Y, int Z) block) => wood.Logs.Contains(block) || wood.Twigs.Contains(block) || leaves.Blocks.Contains(block);
}
