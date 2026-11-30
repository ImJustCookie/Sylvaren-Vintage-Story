using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

public static class CircleInk
{
    public static HashSet<(int X, int Z)> Voxels(Circle circle)
    {
        var ink = new HashSet<(int X, int Z)>();
        for (int place = 0; place < Layout.Places; place++)
        {
            var figure = circle.FigureAt(place);
            foreach (var (a, b) in figure.StrokePairs())
                Draw(ink, Layout.DotCentre(place, a), Layout.DotCentre(place, b), Hand.Seed(place, a, b));
            for (int dot = 0; dot < Figure.Dots; dot++)
                MarkAt(ink, Layout.DotCentre(place, dot), figure.MarkAt(dot));
        }
        foreach (var (a, b) in circle.Lines)
        {
            var (from, to) = (Layout.PlaceCentre(a), Layout.PlaceCentre(b));
            Draw(ink, Toward(from, to, Layout.PlaceRadius), Toward(to, from, Layout.PlaceRadius), Hand.Seed(Layout.Places + a, b));
        }
        ink.RemoveWhere(v => !Layout.InGrid(v.X, v.Z));
        return ink;
    }

    static void Draw(HashSet<(int X, int Z)> ink, (double X, double Z) from, (double X, double Z) to, int seed)
    {
        var points = Hand.Stroke(from, to, seed).Select(p => (X: Cell(p.X), Z: Cell(p.Y))).ToList();
        for (int i = 1; i < points.Count; i++)
            foreach (var voxel in Pixels.Line(points[i - 1].X, points[i - 1].Z, points[i].X, points[i].Z)) ink.Add(voxel);
    }

    static void MarkAt(HashSet<(int X, int Z)> ink, (double X, double Z) dot, Mark mark)
    {
        int x = Cell(dot.X), z = Cell(dot.Z);
        int reach = mark switch { Mark.Dot => 0, Mark.BigDot or Mark.Ring => 1, Mark.DoubleRing => 2, _ => -1 };
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
            {
                int ring = Math.Max(Math.Abs(dx), Math.Abs(dz));
                bool inked = mark switch { Mark.Ring => ring == 1, Mark.DoubleRing => ring == 2, _ => true };
                if (inked) ink.Add((x + dx, z + dz));
            }
    }

    static (double X, double Z) Toward((double X, double Z) from, (double X, double Z) to, double distance)
    {
        double dx = to.X - from.X, dz = to.Z - from.Z, length = Math.Sqrt(dx * dx + dz * dz);
        return (from.X + dx / length * distance, from.Z + dz / length * distance);
    }

    static int Cell(double coordinate) => (int)Math.Floor(coordinate);
}
