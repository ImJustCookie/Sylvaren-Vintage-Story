using System;

namespace Sylvaren.Core.Runes;

// a rune as a chisel leaves it, in pixels
public static class RuneCut
{
    public const int Pixels = 32;

    // from the middle to a dot around it
    public const double Radius = 11;

    const double Middle = (Pixels - 1) / 2.0, Wide = 1;

    // rows from the bottom up
    public static bool[] Of(Figure figure)
    {
        var cut = new bool[Pixels * Pixels];
        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++) cut[y * Pixels + x] = IsCut(figure, x - Middle, y - Middle);
        return cut;
    }

    // up is up here, a screen would have it down
    public static (double X, double Y) Dot(int dot) =>
        dot == Figure.Middle ? (0, 0) : (Radius * Math.Sin(dot * Math.PI / 3), Radius * Math.Cos(dot * Math.PI / 3));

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
            if (a == Figure.Middle || b == Figure.Middle ? IsOnSpoke(Dot(Math.Min(a, b)), x, y) : IsOnArc(a, b, x, y)) return true;
        return false;
    }

    static bool IsOnSpoke((double X, double Y) end, double x, double y)
    {
        double along = Math.Clamp((x * end.X + y * end.Y) / (Radius * Radius), 0, 1);
        return Distance(x - end.X * along, y - end.Y * along) <= Wide;
    }

    static bool IsOnArc(int a, int b, double x, double y)
    {
        int start = b == (a + 1) % Figure.RingDots ? a : b;
        double turn = (Math.Atan2(x, y) / (Math.PI / 3) - start + 2 * Figure.RingDots) % Figure.RingDots;
        return (turn <= 1.05 || turn >= Figure.RingDots - 0.05) && Math.Abs(Distance(x, y) - Radius) <= Wide;
    }

    static double Distance(double x, double y) => Math.Sqrt(x * x + y * y);
}
