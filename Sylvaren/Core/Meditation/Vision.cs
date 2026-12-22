using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Meditation;

public enum Trace
{
    Remains,
    Fire,
    Path,
}

public readonly record struct Point(string Rune, (double X, double Y, double Z) At);

public static class Vision
{
    public const double Together = 2, MoonAway = 12, Cloudy = 0.3;

    public static string RuneOf(Trace trace) => trace switch
    {
        Trace.Remains => "eli",
        Trace.Fire => "fael",
        _ => "vasha",
    };

    public static List<Point> Points((double X, double Y, double Z) centre, double range, int perRune, int total,
        IEnumerable<(Trace Trace, (double X, double Y, double Z) At)> traces,
        IEnumerable<(string Kind, (double X, double Y, double Z) At)> creatures,
        (double X, double Y, double Z)? moon)
    {
        var points = traces.Select(t => new Point(RuneOf(t.Trace), t.At)).Concat(Pairs([.. creatures]))
            .Where(p => Distance(p.At, centre) <= range).ToList();
        if (moon is { } m) points.Add(new("luna", (centre.X + m.X * MoonAway, centre.Y + m.Y * MoonAway, centre.Z + m.Z * MoonAway)));
        return [.. points.GroupBy(p => p.Rune).SelectMany(rune => rune.OrderBy(p => Distance(p.At, centre)).Take(perRune))
            .OrderBy(p => Distance(p.At, centre)).Take(total)];
    }

    public static bool MoonVisible(double sunHeight, double moonHeight, bool open, double precipitation, double clouds) =>
        sunHeight < 0 && moonHeight > 0 && open && precipitation <= 0 && clouds < Cloudy;

    public static bool CanReveal(string rune, IEnumerable<Point> shown, double secondsSince, double chargeSeconds) =>
        secondsSince >= chargeSeconds && shown.Any(point => point.Rune == rune);

    static IEnumerable<Point> Pairs(List<(string Kind, (double X, double Y, double Z) At)> creatures)
    {
        var paired = new HashSet<int>();
        var pairs = from a in Enumerable.Range(0, creatures.Count)
                    from b in Enumerable.Range(0, creatures.Count)
                    where a < b && creatures[a].Kind == creatures[b].Kind && Distance(creatures[a].At, creatures[b].At) <= Together
                    orderby Distance(creatures[a].At, creatures[b].At)
                    select (a, b);
        foreach (var (a, b) in pairs.ToList())
        {
            if (paired.Contains(a) || paired.Contains(b)) continue;
            paired.Add(a);
            paired.Add(b);
            var (p, q) = (creatures[a].At, creatures[b].At);
            yield return new("niraen", ((p.X + q.X) / 2, (p.Y + q.Y) / 2, (p.Z + q.Z) / 2));
        }
    }

    static double Distance((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
        Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));
}
