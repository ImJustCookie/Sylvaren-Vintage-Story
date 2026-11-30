using System.Collections.Generic;

namespace Sylvaren.Core.Circles;

public static class LinkRoute
{
    static readonly double[] bows = [0.35, -0.35, 0.6, -0.6, 0.85, -0.85];
    const int Samples = 24;

    // centre only decides which side is tried first
    public static (double X, double Y) Control((double X, double Y) a, (double X, double Y) b, (double X, double Y) centre,
        IReadOnlyList<(double X, double Y, double R)> obstacles)
    {
        (double X, double Y) middle = ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        if (Clears(a, middle, b, obstacles)) return middle;

        double length = Geometry.Distance(a, b);
        if (length < 1e-9) return middle;
        var (nx, ny) = (-(b.Y - a.Y) / length, (b.X - a.X) / length);
        if (nx * (centre.X - middle.X) + ny * (centre.Y - middle.Y) < 0) (nx, ny) = (-nx, -ny);
        foreach (double bow in bows)
        {
            (double X, double Y) control = (middle.X + nx * bow * length, middle.Y + ny * bow * length);
            if (Clears(a, control, b, obstacles)) return control;
        }
        return middle;
    }

    public static (double X, double Y) PointOn((double X, double Y) a, (double X, double Y) control, (double X, double Y) b, double t)
    {
        double u = 1 - t;
        return (u * u * a.X + 2 * u * t * control.X + t * t * b.X, u * u * a.Y + 2 * u * t * control.Y + t * t * b.Y);
    }

    static bool Clears((double X, double Y) a, (double X, double Y) control, (double X, double Y) b, IReadOnlyList<(double X, double Y, double R)> obstacles)
    {
        for (int i = 1; i < Samples; i++)
        {
            var p = PointOn(a, control, b, (double)i / Samples);
            foreach (var o in obstacles)
                if (Geometry.Distance(p, (o.X, o.Y)) < o.R) return false;
        }
        return true;
    }
}
