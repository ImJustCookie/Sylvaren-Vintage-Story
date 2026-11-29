using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Circles;

public enum BridgeFault
{
    WrongCount,
    Crossing,
    Through,
    ToNothing,
    Apart,
}

public static class Bridges
{
    public static List<BridgeFault> Faults(IReadOnlyDictionary<int, int> notchesByPlace, IReadOnlyCollection<(int A, int B)> lines)
    {
        var faults = new List<BridgeFault>();
        var written = notchesByPlace.Keys.ToList();

        if (lines.Any(l => !notchesByPlace.ContainsKey(l.A) || !notchesByPlace.ContainsKey(l.B))) faults.Add(BridgeFault.ToNothing);
        if (written.Any(p => lines.Count(l => l.A == p || l.B == p) != notchesByPlace[p])) faults.Add(BridgeFault.WrongCount);
        if (lines.Any(l => written.Any(p => p != l.A && p != l.B && Through(l, p)))) faults.Add(BridgeFault.Through);
        if (lines.Any(l => lines.Any(m => Cross(l, m)))) faults.Add(BridgeFault.Crossing);
        if (!Joined(written, lines)) faults.Add(BridgeFault.Apart);
        return faults;
    }

    static bool Through((int A, int B) line, int place)
    {
        var (ax, az) = Layout.PlaceCentre(line.A);
        var (bx, bz) = Layout.PlaceCentre(line.B);
        var (px, pz) = Layout.PlaceCentre(place);
        double dx = bx - ax, dz = bz - az;
        double t = Math.Clamp(((px - ax) * dx + (pz - az) * dz) / (dx * dx + dz * dz), 0, 1);
        double x = ax + t * dx - px, z = az + t * dz - pz;
        return Math.Sqrt(x * x + z * z) < Layout.PlaceRadius;
    }

    static bool Cross((int A, int B) l, (int A, int B) m)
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
