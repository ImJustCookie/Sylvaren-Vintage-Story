using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Circles;

public static class CircleFit
{
    // the drawn ring has to sit in the 3x3 and be about as wide, 22.5 is a perfect one
    public const double MinRadius = 19, MaxRadius = 24;
    public const double Tolerance = 3;
    public const double OnTheLine = 0.75;
    public const double AllTheWayRound = 0.85;
    const int Sectors = 36;

    // world voxels (block * 16 + voxel) in, centre's block out
    public static (int X, int Z)? Centre(IReadOnlyCollection<(int X, int Z)> marks)
    {
        if (marks.Count < Sectors) return null;
        double meanX = marks.Average(m => m.X + 0.5), meanZ = marks.Average(m => m.Z + 0.5);
        double suu = 0, svv = 0, suv = 0, suuu = 0, svvv = 0, suvv = 0, svuu = 0;
        foreach (var (x, z) in marks)
        {
            double u = x + 0.5 - meanX, v = z + 0.5 - meanZ;
            suu += u * u; svv += v * v; suv += u * v;
            suuu += u * u * u; svvv += v * v * v; suvv += u * v * v; svuu += v * u * u;
        }
        double det = suu * svv - suv * suv;
        if (Math.Abs(det) < 1e-9) return null;
        double bu = (suuu + suvv) / 2, bv = (svvv + svuu) / 2;
        double cu = (bu * svv - bv * suv) / det, cv = (suu * bv - suv * bu) / det;
        double radius = Math.Sqrt(cu * cu + cv * cv + (suu + svv) / marks.Count);
        if (radius < MinRadius || radius > MaxRadius) return null;

        double cx = meanX + cu, cz = meanZ + cv;
        int blockX = (int)Math.Floor(cx / 16), blockZ = (int)Math.Floor(cz / 16);
        var sectors = new bool[Sectors];
        int onTheLine = 0;
        foreach (var (x, z) in marks)
        {
            double dx = x + 0.5 - cx, dz = z + 0.5 - cz;
            if (Math.Abs(Math.Sqrt(dx * dx + dz * dz) - radius) > Tolerance) continue;
            if (!Layout.InGrid(x - (blockX - 1) * 16, z - (blockZ - 1) * 16)) return null;
            onTheLine++;
            sectors[(int)((Math.Atan2(dz, dx) + Math.PI) / (2 * Math.PI) * Sectors) % Sectors] = true;
        }
        if (onTheLine < OnTheLine * marks.Count || sectors.Count(s => s) < AllTheWayRound * Sectors) return null;
        return (blockX, blockZ);
    }
}
