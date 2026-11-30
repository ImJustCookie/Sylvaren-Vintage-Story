using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Circles;

public enum RingVerdict { NotARing, TooSmall, TooBig, OffTheGrid, Fits }

public static class CircleFit
{
    // the drawn ring has to sit in the 3x3 and be about as wide, 22.5 is a perfect one
    public const double MinRadius = 19, MaxRadius = 27;
    public const double Tolerance = 2;
    public const double OnTheLine = 0.85;
    public const double AllTheWayRound = 0.95;
    public const int Slip = 4;
    public const int Gap = 2;
    const int Sectors = 36;

    // world voxels (block * 16 + voxel) in, the centre's block out
    // others: chalk around that isn't the ring, what's inside it counts against it
    public static (RingVerdict Verdict, int X, int Z) Read(IReadOnlyCollection<(int X, int Z)> marks, IEnumerable<(int X, int Z)>? others = null)
    {
        if (marks.Count < Sectors) return (RingVerdict.NotARing, 0, 0);
        double meanX = marks.Average(m => m.X + 0.5), meanZ = marks.Average(m => m.Z + 0.5);
        double suu = 0, svv = 0, suv = 0, suuu = 0, svvv = 0, suvv = 0, svuu = 0;
        foreach (var (x, z) in marks)
        {
            double u = x + 0.5 - meanX, v = z + 0.5 - meanZ;
            suu += u * u; svv += v * v; suv += u * v;
            suuu += u * u * u; svvv += v * v * v; suvv += u * v * v; svuu += v * u * u;
        }
        double det = suu * svv - suv * suv;
        if (Math.Abs(det) < 1e-9) return (RingVerdict.NotARing, 0, 0);
        double bu = (suuu + suvv) / 2, bv = (svvv + svuu) / 2;
        double cu = (bu * svv - bv * suv) / det, cv = (suu * bv - suv * bu) / det;
        double radius = Math.Sqrt(cu * cu + cv * cv + (suu + svv) / marks.Count);

        double cx = meanX + cu, cz = meanZ + cv;
        int blockX = (int)Math.Floor(cx / 16), blockZ = (int)Math.Floor(cz / 16);
        var sectors = new bool[Sectors];
        int onTheLine = 0;
        bool spills = false;
        foreach (var (x, z) in marks)
        {
            double dx = x + 0.5 - cx, dz = z + 0.5 - cz;
            if (Math.Abs(Math.Sqrt(dx * dx + dz * dz) - radius) > Tolerance) continue;
            onTheLine++;
            spills |= !InThreeByThree(x - (blockX - 1) * 16, z - (blockZ - 1) * 16);
            sectors[(int)((Math.Atan2(dz, dx) + Math.PI) / (2 * Math.PI) * Sectors) % Sectors] = true;
        }
        int inside = 0;
        foreach (var (x, z) in others ?? [])
        {
            double dx = x + 0.5 - cx, dz = z + 0.5 - cz;
            if (Math.Sqrt(dx * dx + dz * dz) < radius - Tolerance) inside++;
        }
        if (onTheLine < OnTheLine * (marks.Count + inside) || sectors.Count(s => s) < AllTheWayRound * Sectors) return (RingVerdict.NotARing, 0, 0);
        if (radius < MinRadius) return (RingVerdict.TooSmall, 0, 0);
        if (radius > MaxRadius) return (RingVerdict.TooBig, 0, 0);
        if (spills) return (RingVerdict.OffTheGrid, 0, 0);
        return (RingVerdict.Fits, blockX, blockZ);
    }

    // only the chalk joined to where the stroke ended, so drawings next to it don't count
    public static List<(int X, int Z)> JoinedTo((int X, int Z) start, IReadOnlySet<(int X, int Z)> marks)
    {
        var found = new HashSet<(int X, int Z)>();
        var todo = new Stack<(int X, int Z)>();
        todo.Push(start);
        while (todo.Count > 0)
        {
            var (x, z) = todo.Pop();
            for (int dx = -Gap; dx <= Gap; dx++)
                for (int dz = -Gap; dz <= Gap; dz++)
                    if (marks.Contains((x + dx, z + dz)) && found.Add((x + dx, z + dz))) todo.Push((x + dx, z + dz));
        }
        return [.. found];
    }

    // a hand hugging the edge slips over it a little
    static bool InThreeByThree(int x, int z) => x >= -Slip && z >= -Slip && x < Layout.Size + Slip && z < Layout.Size + Slip;
}
