using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Runes;

// a rune of a player's own, like no other in the world even turned
public static class TrueName
{
    public static Figure Draw(long seed, string uid, WorldScript script, IEnumerable<Figure> others)
    {
        var random = new Random(WorldScript.Hash(seed, "name:" + uid));
        var taken = others.SelectMany(WorldScript.Turns).ToHashSet();
        Figure name;
        do name = WorldScript.Draw(random);
        while (script.Read(name) != null || taken.Contains(name));
        return name;
    }

    // as a hand would write it, each stroke from where another one has been
    public static List<(int From, int To)> Written(Figure name)
    {
        var left = name.StrokePairs().ToList();
        var written = new List<(int From, int To)>();
        while (left.Count > 0)
        {
            int last = written.Count > 0 ? written[^1].To : left[0].A;
            var next = left.OrderBy(stroke => stroke.A == last || stroke.B == last ? 0 : written.Any(w => Touches(w, stroke.A) || Touches(w, stroke.B)) ? 1 : 2).First();
            left.Remove(next);
            bool isBack = next.B == last || next.A != last && written.Any(w => Touches(w, next.B)) && !written.Any(w => Touches(w, next.A));
            written.Add(isBack ? (next.B, next.A) : next);
        }
        return written;

        static bool Touches((int From, int To) stroke, int dot) => stroke.From == dot || stroke.To == dot;
    }

    // the middle of what is drawn, a dot is 1 away from the middle of the figure
    public static (double X, double Y) CentreOf(Figure name)
    {
        var seen = name.StrokePairs().SelectMany(stroke => new[] { (Dot: stroke.A, Out: 0.0), (Dot: stroke.B, Out: 0.0) })
            .Concat(Enumerable.Range(0, Figure.Dots).Where(dot => name.MarkAt(dot) != Mark.None).Select(dot => (Dot: dot, Out: name.MarkAt(dot) == Mark.Dot ? 0.1 : 0.2)))
            .Select(seen => (X: seen.Dot == Figure.Middle ? 0 : Math.Sin(seen.Dot * Math.PI / 3), Y: seen.Dot == Figure.Middle ? 0 : Math.Cos(seen.Dot * Math.PI / 3), seen.Out)).ToList();
        if (seen.Count == 0) return (0, 0);
        return ((seen.Min(at => at.X - at.Out) + seen.Max(at => at.X + at.Out)) / 2, (seen.Min(at => at.Y - at.Out) + seen.Max(at => at.Y + at.Out)) / 2);
    }
}
