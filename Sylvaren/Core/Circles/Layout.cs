using System;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

// in voxels on the ground, 16 per block, z grows towards the south
public static class Layout
{
    public const int Size = 48;
    public const int Heart = 0;
    public const int Places = 9;
    public const int MaxSize = 3;
    public const double Centre = Size / 2.0;
    public const double OuterRing = 0.47 * Size, InnerRing = 0.45 * Size;
    public const double PlaceRing = 15;
    public const double RuneRadius = 0.085 * Size;
    public const double DotReach = 0.21;

    static readonly (double Angle, double Radius)[] places = Placed();

    public static double PlaceRadius => LetterRadius(MaxSize);

    public static double LetterRadius(int size) => RuneRadius * (1 + 0.2 * (size - 1));

    public static (double X, double Z) PlaceCentre(int place) =>
        (Centre + Math.Cos(places[place].Angle) * places[place].Radius, Centre + Math.Sin(places[place].Angle) * places[place].Radius);

    public static double Rotation(int place) => places[place].Angle + Math.PI / 2;

    public static (double X, double Z) DotCentre(int place, int dot, int size = MaxSize) =>
        Rosette(PlaceCentre(place), LetterRadius(size), Rotation(place), dot);

    public static (double X, double Y) Rosette((double X, double Y) centre, double radius, double rotation, int dot) =>
        dot == Figure.Middle ? centre : Geometry.OnCircle(centre, radius, rotation - Math.PI / 2 + dot * Math.PI / 3);

    public static bool InGrid(int x, int z) => x >= 0 && z >= 0 && x < Size && z < Size;

    public static int? PlaceAt(double x, double z)
    {
        int? best = null;
        double bestDistance = RuneRadius * 1.4;
        for (int place = 0; place < Places; place++)
        {
            double distance = Geometry.Distance((x, z), PlaceCentre(place));
            if (distance < bestDistance) (best, bestDistance) = (place, distance);
        }
        return best;
    }

    // x, y around an upright rune of radius 1
    public static int? DotOnRune(double x, double y)
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
        {
            var (dx, dy) = Rosette((0, 0), 1, 0, dot);
            if (Math.Abs(x - dx) < DotReach && Math.Abs(y - dy) < DotReach) return dot;
        }
        return null;
    }

    static (double, double)[] Placed()
    {
        var placed = new (double, double)[Places];
        placed[Heart] = (-Math.PI / 2, 0);
        for (int place = 1; place < Places; place++) placed[place] = (-Math.PI / 2 + 2 * Math.PI * (place - 1) / (Places - 1), PlaceRing);
        return placed;
    }
}
