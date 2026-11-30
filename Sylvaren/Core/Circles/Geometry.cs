using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Circles;

public static class Geometry
{
    public static double Distance((double X, double Y) a, (double X, double Y) b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    public static (double X, double Y) Centroid(IEnumerable<(double X, double Y)> points)
    {
        var list = points.ToList();
        return (list.Average(p => p.X), list.Average(p => p.Y));
    }

    public static (double X, double Y) OnCircle((double X, double Y) centre, double radius, double angle) =>
        (centre.X + Math.Cos(angle) * radius, centre.Y + Math.Sin(angle) * radius);
}
