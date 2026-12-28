using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// a flat place in the bark for a rune, on the heart's side; At is its lowest and leftmost block
public readonly record struct RunePlace((int X, int Y, int Z) At, int Size)
{
    const int Around = 7, Clear = 3;

    // how high a player on the ground can carve
    const int InReach = 6;

    // what a place costs for each block it is off the arc around the heart, set back, or out of reach
    const double Uneven = 0.6, TooHigh = 0.7, TooFar = 2.6;

    // two blocks wide beside a big heart, when the bark has room; fewer than asked on a twisted trunk
    public static IReadOnlyList<RunePlace> Find(IReadOnlySet<(int X, int Y, int Z)> logs, HeartPlace heart, int count, Func<(int X, int Y, int Z), bool> isOpen)
    {
        IReadOnlyList<RunePlace> best = [];
        for (int size = heart.Width >= 3 ? 2 : 1; size >= 1; size--)
        {
            var (found, worst) = Find(logs, heart, count, size, isOpen);
            // small ones close together look better than big ones scattered about
            if (found.Count > best.Count || size == 1 && found.Count == count) best = found;
            if (best.Count == count && worst <= TooFar) break;
        }
        return best;
    }

    static (List<RunePlace> Found, double Worst) Find(IReadOnlySet<(int X, int Y, int Z)> logs, HeartPlace heart, int count, int size, Func<(int X, int Y, int Z), bool> isOpen)
    {
        var (at, side, wide) = (heart.At, heart.Side, heart.Width);
        // an even heart is up and right of its block
        double centre = wide % 2 == 0 ? 0.5 : 0, far = (wide + size) / 2.0, arc = wide > 3 ? far + 0.6 : far;
        var spots = (from right in Enumerable.Range(-Around, 2 * Around + 1) from up in Enumerable.Range(-Around, 2 * Around + 1) select Front(right, up)).OfType<(int Right, int Up, int Ahead)>().ToList();
        var chosen = new List<(int Right, int Up, int Ahead)>();
        double worst = 0;
        for (int i = 0; i < count; i++)
        {
            double turn = count == 1 ? 0 : Math.PI * i / (count - 1) - Math.PI / 2, right = Math.Sin(turn) * arc, up = Math.Cos(turn) * arc;
            var free = spots.Where(spot => chosen.All(other => Math.Abs(other.Right - spot.Right) >= size || Math.Abs(other.Up - spot.Up) >= size)).ToList();
            if (free.Count == 0) break;
            var nearest = free.MinBy(Cost);
            worst = Math.Max(worst, Cost(nearest));
            chosen.Add(nearest);

            double Cost((int Right, int Up, int Ahead) spot) => Math.Abs(Off(spot.Right) - right) + Math.Abs(Off(spot.Up) - up) + Uneven * Math.Abs(spot.Ahead)
                + TooHigh * Math.Max(0, spot.Up + at.Y + size - InReach);
        }
        return ([.. chosen.Select(spot => new RunePlace(Cell(spot.Right, spot.Up, spot.Ahead), size))], worst);

        // from the middle of the heart to the middle of a place
        double Off(int step) => step + (size - 1) / 2.0 - centre;

        (int X, int Y, int Z) Cell(int right, int up, int ahead) => (at.X + side.Z * right + side.X * ahead, at.Y + up, at.Z - side.X * right + side.Z * ahead);

        (int, int, int)? Front(int right, int up)
        {
            if (at.Y + up < 0 || Math.Abs(Off(right)) < far && Math.Abs(Off(up)) < far) return null;
            for (int ahead = Clear; ahead >= -Clear; ahead--)
                if ((from r in Enumerable.Range(right, size) from u in Enumerable.Range(up, size) select (r, u)).All(part => IsBark(part.r, part.u, ahead))) return (right, up, ahead);
            return null;
        }

        bool IsBark(int right, int up, int ahead) => logs.Contains(Cell(right, up, ahead)) && isOpen(Cell(right, up, ahead + 1))
            && Enumerable.Range(1, Clear).All(more => !logs.Contains(Cell(right, up, ahead + more)));
    }
}
