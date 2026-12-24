using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Circles;

public static class WordCircle
{
    const double Margin = 1.18, BiteDepth = 0.1, GrowthPerWeight = 0.1, MaxShareOfBorder = 0.85;
    const int MaxWeight = 5;

    public static List<(double X, double Y, double R, int Runes)> Of(Circle circle)
    {
        var words = new List<(double X, double Y, double R, int Runes)>();
        if (circle.FigureAt(Layout.Heart).IsEmpty) return words;
        var seen = new HashSet<int>();
        for (int start = 1; start < Layout.Places; start++)
        {
            if (circle.FigureAt(start).IsEmpty || !seen.Add(start)) continue;
            var group = new List<int> { start };
            for (int i = 0; i < group.Count; i++)
                foreach (var (a, b) in circle.Lines)
                {
                    int other = a == group[i] ? b : b == group[i] ? a : -1;
                    if (other > Layout.Heart && !circle.FigureAt(other).IsEmpty && seen.Add(other)) group.Add(other);
                }
            if (!group.Any(place => circle.HasLine(place, Layout.Heart))) continue;
            int runes = group.Count;
            group.Add(Layout.Heart);
            var (x, y, r) = Place([.. group.Select(place => ((double, double))Layout.PlaceCentre(place))], Layout.RuneRadius,
                (Layout.Centre, Layout.Centre), Layout.InnerRing, group.Sum(place => circle.SizeAt(place) - 1));
            words.Add((x, y, r, runes));
        }
        return words;
    }

    public static (double X, double Y, double R) Place(IReadOnlyList<(double X, double Y)> runes, double runeRadius,
        (double X, double Y) centre, double border, int extraWeight = 0)
    {
        var middle = Geometry.Centroid(runes);
        double radius = runes.Max(p => Geometry.Distance(p, middle)) + runeRadius * 0.6;
        radius *= Margin * (1 + GrowthPerWeight * Math.Clamp(extraWeight, 0, MaxWeight));
        radius = Math.Min(radius, border * MaxShareOfBorder);

        if (Geometry.Distance(middle, centre) < 1e-9) return (middle.X, middle.Y, radius);
        double biting = Math.Max(0, border + radius * BiteDepth - radius);
        var (x, y) = Geometry.OnCircle(centre, biting, Math.Atan2(middle.Y - centre.Y, middle.X - centre.X));
        return (x, y, radius);
    }
}
