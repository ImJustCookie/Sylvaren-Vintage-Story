using System;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

// in voxels on the ground, 16 per block, z grows towards the south
public static class Layout
{
    public const int Size = 48;
    public const int Heart = 0;
    public const int Places = 9;
    public const double Centre = Size / 2.0;
    public const double OuterRing = 22.5;
    public const double PlaceRing = 15;
    public const double DotRing = 4;
    public const double PlaceRadius = DotRing + 1.5;
    public const double DotReach = 1.5;

    public static (double X, double Z) PlaceCentre(int place) =>
        place == Heart ? (Centre, Centre) : Around(Centre, Centre, PlaceRing, (place - 1) * 45);

    public static (double X, double Z) DotCentre(int place, int dot)
    {
        var (x, z) = PlaceCentre(place);
        return dot == Figure.Middle ? (x, z) : Around(x, z, DotRing, dot * 60);
    }

    public static bool InGrid(int x, int z) => x >= 0 && z >= 0 && x < Size && z < Size;

    public static bool InRing(int x, int z) =>
        InGrid(x, z) && Math.Abs(Distance(x + 0.5, z + 0.5, Centre, Centre) - OuterRing) < 0.5;

    public static int? PlaceAt(double x, double z)
    {
        for (int place = 0; place < Places; place++)
        {
            var (px, pz) = PlaceCentre(place);
            if (Distance(x, z, px, pz) <= PlaceRadius) return place;
        }
        return null;
    }

    public static int? DotAt(int place, double x, double z)
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
        {
            var (dx, dz) = DotCentre(place, dot);
            if (Distance(x, z, dx, dz) <= DotReach) return dot;
        }
        return null;
    }

    static (double X, double Z) Around(double x, double z, double radius, double degrees)
    {
        double a = degrees * Math.PI / 180;
        return (x + radius * Math.Sin(a), z - radius * Math.Cos(a));
    }

    static double Distance(double x1, double z1, double x2, double z2) => Math.Sqrt((x1 - x2) * (x1 - x2) + (z1 - z2) * (z1 - z2));
}
