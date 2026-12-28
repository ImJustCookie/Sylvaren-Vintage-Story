using System;
using System.Linq;

namespace Sylvaren.Core.Runes;

// a rune as a chisel leaves it, in pixels
public static class RuneCut
{
    public const int Pixels = 32;

    // from the middle to a dot around it
    public const double Radius = 11;

    const double Middle = (Pixels - 1) / 2.0, Wide = 1, Finger = 2;

    // rows from the bottom up
    public static bool[] Of(Figure figure)
    {
        var cut = new bool[Pixels * Pixels];
        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++) cut[y * Pixels + x] = IsCut(figure, x - Middle, y - Middle);
        return cut;
    }

    // up is up here, a screen would have it down; between whole pixels, or a mark is off its middle
    public static (double X, double Y) Dot(int dot) =>
        dot == Figure.Middle ? (0, 0) : (Math.Round(Radius * Math.Sin(dot * Math.PI / 3)), Math.Truncate(Radius * Math.Cos(dot * Math.PI / 3)));

    // what is left once rubbed there, before: when the button went down
    public static Figure Rubbed(Figure before, Figure figure, double x, double y)
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
            if (before.MarkAt(dot) != Mark.None && Distance(x - Dot(dot).X, y - Dot(dot).Y) < Finger + 2) return figure.WithMark(dot, Mark.None);
        // where several meet, none goes
        var under = figure.StrokePairs().Where(stroke => IsOn(stroke.A, stroke.B, x, y, Finger)).Take(2).ToList();
        return under.Count == 1 ? figure.Without(under[0].A, under[0].B) : figure;
    }

    static bool IsOn(int a, int b, double x, double y, double wide) =>
        a == Figure.Middle || b == Figure.Middle ? IsOnSpoke(Dot(Math.Min(a, b)), x, y, wide) : IsOnArc(a, b, x, y, wide);

    static bool IsCut(Figure figure, double x, double y)
    {
        for (int dot = Figure.Dots - 1; dot >= 0; dot--)
        {
            var mark = figure.MarkAt(dot);
            if (mark == Mark.None) continue;
            double away = Distance(x - Dot(dot).X, y - Dot(dot).Y);
            switch (mark)
            {
                case Mark.Dot when away < 2.3:
                case Mark.BigDot when away < 3.7:
                    return true;
                // nothing runs through a ring
                case Mark.Ring when away < 4.6:
                    return away > 2.6;
                case Mark.DoubleRing when away < 4.6:
                    return away is > 2.6 or < 1.3;
            }
        }
        foreach (var (a, b) in figure.StrokePairs())
            if (IsOn(a, b, x, y, Wide)) return true;
        return false;
    }

    static bool IsOnSpoke((double X, double Y) end, double x, double y, double wide)
    {
        double along = Math.Clamp((x * end.X + y * end.Y) / (end.X * end.X + end.Y * end.Y), 0, 1);
        return Distance(x - end.X * along, y - end.Y * along) <= wide;
    }

    static bool IsOnArc(int a, int b, double x, double y, double wide)
    {
        int start = b == (a + 1) % Figure.RingDots ? a : b;
        double turn = (Math.Atan2(x, y) / (Math.PI / 3) - start + 2 * Figure.RingDots) % Figure.RingDots;
        return (turn <= 1.05 || turn >= Figure.RingDots - 0.05) && Math.Abs(Distance(x, y) - Radius) <= wide;
    }

    static double Distance(double x, double y) => Math.Sqrt(x * x + y * y);
}
