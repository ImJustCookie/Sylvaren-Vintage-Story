using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Meditation;

public enum Trace
{
    Remains,
    Fire,
    Dark,
    Trunk,
    Flowers,
    Water,
}

public readonly record struct Point(string Rune, (double X, double Y, double Z) At);

public static class Vision
{
    public const double Together = 2, Apart = 6, MoonAway = 12, Close = 2, Cloudy = 0.3;
    public const string Moon = "luna";

    public static string RuneOf(Trace trace) => trace switch
    {
        Trace.Remains => "eli",
        Trace.Fire => "fael",
        Trace.Trunk => "silva",
        Trace.Flowers => "daelen",
        Trace.Water => "avaen",
        _ => "thal",
    };

    public static List<Point> Points((double X, double Y, double Z) centre, double range, int perRune, int total,
        IEnumerable<(Trace Trace, (double X, double Y, double Z) At)> traces,
        IEnumerable<(string Kind, (double X, double Y, double Z) At)> creatures,
        (double X, double Y, double Z)? moon)
    {
        var points = traces.Select(t => new Point(RuneOf(t.Trace), t.At)).Concat(Pairs([.. creatures]))
            .Where(p => Distance(p.At, centre) <= range).ToList();
        // whole blocks: the moon never stops moving, and every change resends the vision
        if (moon is { } m) points.Add(new(Moon, (Math.Round(centre.X + m.X * MoonAway), Math.Round(centre.Y + m.Y * MoonAway), Math.Round(centre.Z + m.Z * MoonAway))));
        return [.. points.GroupBy(p => p.Rune).SelectMany(rune => Spread(rune.OrderBy(p => Distance(p.At, centre)), perRune))
            .OrderBy(p => Distance(p.At, centre)).Take(total)];
    }

    public static bool MoonVisible(double sunHeight, double moonHeight, bool open, double precipitation, double clouds) =>
        sunHeight < 0 && moonHeight > 0 && open && precipitation <= 0 && clouds < Cloudy;

    // doors let daylight through, so only a room mostly under open sky or glass counts as lit by the sun
    public static bool IsDark(int exits, int underSky, int underRoof, bool lit) => exits == 0 && underSky <= underRoof && !lit;

    public static bool IsAmongFlowers(int others) => others >= 3;

    // the block in front of a trunk, on the side of whoever sits there
    public static (int X, int Z) Towards(double x, double z) => Math.Abs(x) >= Math.Abs(z) ? (Math.Sign(x), 0) : (0, Math.Sign(z));

    // near the middle of the room, but not in the face of whoever sits there
    public static (double X, double Y, double Z) DarkSpot(IEnumerable<(double X, double Y, double Z)> room, (double X, double Y, double Z) middle, (double X, double Y, double Z) eyes) =>
        room.OrderBy(at => Distance(at, eyes) < Close).ThenBy(at => Distance(at, middle)).First();

    public static bool CanReveal(string rune, IEnumerable<Point> shown, double secondsSince, double chargeSeconds) =>
        secondsSince >= chargeSeconds && shown.Any(point => point.Rune == rune);

    // a row of torches would otherwise show the same rune twice side by side
    static List<Point> Spread(IEnumerable<Point> nearestFirst, int count)
    {
        var kept = new List<Point>();
        foreach (var point in nearestFirst)
            if (kept.Count < count && kept.All(k => Distance(k.At, point.At) >= Apart)) kept.Add(point);
        return kept;
    }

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
