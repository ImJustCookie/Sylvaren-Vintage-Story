using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

public enum BridgeFault
{
    OpenMark,
    Apart,
}

public static class Bridges
{
    // by size: neighbours and the heart, two places over, anywhere
    public static readonly double[] Reach = [0, 15.5, 22, double.PositiveInfinity];

    public static int MarkTowards(int from, int to)
    {
        var (ax, az) = Layout.PlaceCentre(from);
        var (bx, bz) = Layout.PlaceCentre(to);
        double off = Math.Atan2(bz - az, bx - ax) - (Layout.Rotation(from) - Math.PI / 2);
        int dot = (int)Math.Floor(off / (Math.PI / 3) + 0.5);
        return (dot % Figure.RingDots + Figure.RingDots) % Figure.RingDots;
    }

    public static bool IsExit(Figure figure, int dot) => dot < Figure.RingDots && figure.MarkAt(dot) != Mark.None;

    public static bool CanDraw(Circle circle, int a, int b) =>
        !circle.HasLine(a, b) && Free(circle, a, MarkTowards(a, b)) && Free(circle, b, MarkTowards(b, a)) && Stands(circle, a, b);

    public static bool Stands(Circle circle, int a, int b)
    {
        if (a == b || circle.FigureAt(a).IsEmpty || circle.FigureAt(b).IsEmpty) return false;
        if (!IsExit(circle.FigureAt(a), MarkTowards(a, b)) || !IsExit(circle.FigureAt(b), MarkTowards(b, a))) return false;
        double length = Geometry.Distance(Layout.PlaceCentre(a), Layout.PlaceCentre(b));
        if (length > Reach[circle.SizeAt(a)] || length > Reach[circle.SizeAt(b)]) return false;
        if (Written(circle).Any(p => p != a && p != b && Clearance(p, a, b) < Layout.LetterRadius(circle.SizeAt(p)))) return false;
        return !circle.Lines.Any(m => Cross((a, b), m));
    }

    public static int Prune(Circle circle)
    {
        var broken = circle.Lines.Where(l => !Stands(circle, l.A, l.B)).ToList();
        foreach (var (a, b) in broken) circle.RemoveLine(a, b);
        return broken.Count;
    }

    public static List<BridgeFault> Faults(Circle circle)
    {
        var faults = new List<BridgeFault>();
        var written = Written(circle);
        if (written.Any(p => Enumerable.Range(0, Figure.RingDots).Any(dot => IsExit(circle.FigureAt(p), dot) && Free(circle, p, dot))))
            faults.Add(BridgeFault.OpenMark);
        if (!Joined(written, circle.Lines)) faults.Add(BridgeFault.Apart);
        return faults;
    }

    static List<int> Written(Circle circle) => [.. Enumerable.Range(0, Layout.Places).Where(p => !circle.FigureAt(p).IsEmpty)];

    static bool Free(Circle circle, int place, int dot) =>
        !circle.Lines.Any(l => (l.A == place && MarkTowards(place, l.B) == dot) || (l.B == place && MarkTowards(place, l.A) == dot));

    public static double Clearance(int place, int a, int b)
    {
        var (ax, az) = Layout.PlaceCentre(a);
        var (bx, bz) = Layout.PlaceCentre(b);
        var (px, pz) = Layout.PlaceCentre(place);
        double dx = bx - ax, dz = bz - az;
        double t = Math.Clamp(((px - ax) * dx + (pz - az) * dz) / (dx * dx + dz * dz), 0, 1);
        double x = ax + t * dx - px, z = az + t * dz - pz;
        return Math.Sqrt(x * x + z * z);
    }

    public static bool Cross((int A, int B) l, (int A, int B) m)
    {
        if (l.A == m.A || l.A == m.B || l.B == m.A || l.B == m.B) return false;
        var (p, q, r, s) = (Layout.PlaceCentre(l.A), Layout.PlaceCentre(l.B), Layout.PlaceCentre(m.A), Layout.PlaceCentre(m.B));
        return Side(p, q, r) * Side(p, q, s) < 0 && Side(r, s, p) * Side(r, s, q) < 0;
    }

    static double Side((double X, double Z) a, (double X, double Z) b, (double X, double Z) c) =>
        (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);

    static bool Joined(List<int> written, IReadOnlyCollection<(int A, int B)> lines)
    {
        if (written.Count == 0) return true;
        var reached = new HashSet<int> { written[0] };
        for (bool grew = true; grew;)
        {
            grew = false;
            foreach (var (a, b) in lines)
            {
                if (reached.Contains(a) && reached.Add(b)) grew = true;
                if (reached.Contains(b) && reached.Add(a)) grew = true;
            }
        }
        return written.All(reached.Contains);
    }
}
