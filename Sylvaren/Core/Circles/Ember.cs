namespace Sylvaren.Core.Circles;

// runs round the border from where the circle was closed, faster and faster, then in to the middle ; times go from 0 to 1
public static class Ember
{
    public const double Arrives = 0.85, Trail = 0.15, Flight = 0.12, Warm = 0.3, Hot = 0.45, Cold = 0.8;
    const double Round = 0.5, Haste = 1.6, Vivid = 1.5;

    // a little past the stroke that closed the circle
    public static readonly double DiesAt = Arrives * Math.Pow(1.2 * Round * Gap.Half / Math.PI, 1 / Haste);

    public static readonly (double R, double G, double B) Ash = (0.24, 0.22, 0.21);

    static readonly (double Until, double Bright)[] heats = [(0.1, 1.6), (0.25, 1.15), (Hot, 1), (0.62, 0.62), (Cold, 0.36)];

    public static double ReachedAt(double x, double z, int gap)
    {
        double dx = x - Layout.Centre, dz = z - Layout.Centre, far = Math.Sqrt(dx * dx + dz * dz), edge = Layout.InnerRing - 0.5;
        double way = far > edge
            ? Round * Math.Abs(Math.IEEERemainder(Math.Atan2(dz, dx) - Gap.Centre(gap), 2 * Math.PI)) / Math.PI
            : Round + (1 - Round) * (1 - far / edge);
        return Arrives * Math.Pow(way, 1 / Haste);
    }

    public static double Lasts(bool dies) => dies ? DiesAt + Trail : 1;

    // 0 when the ember arrives, 1 when it has gone cold
    public static double? AgeAt(double reachedAt, double done, bool dies) =>
        done < reachedAt || (dies && reachedAt > DiesAt) ? null : Math.Min((done - reachedAt) / Trail, 1);

    // what leaves the burning chalk gathers in the middle, and draws together once all of it is there ; width in blocks
    public static (double Share, double Width) CloudAt(double done)
    {
        double share = Math.Clamp((done - Flight) / (Arrives - Flight), 0, 1);
        return (share, (0.1 + 0.28 * share) * (1 - 0.8 * DrawnAt(done)));
    }

    static double DrawnAt(double done) => Math.Clamp((done - Arrives) / (1 - Arrives), 0, 1);

    public static double LightAt(double done, bool dies)
    {
        if (dies) return done < DiesAt ? done / Arrives : Math.Max(0, 1 - (done - DiesAt) / Trail) * DiesAt / Arrives;
        return 0.6 * Math.Min(done / Arrives, 1) + 0.4 * DrawnAt(done);
    }

    public static (double R, double G, double B) Colour(IReadOnlyList<float> tint, double age)
    {
        double grey = (tint[0] + tint[1] + tint[2]) / 3;
        foreach (var (until, bright) in heats)
            if (age < until) return (Lit(tint[0], grey, bright), Lit(tint[1], grey, bright), Lit(tint[2], grey, bright));
        return Ash;
    }

    // above 1 it turns towards white
    static double Lit(double tint, double grey, double bright)
    {
        double vivid = Math.Clamp(grey + (tint - grey) * Vivid, 0, 1);
        return bright > 1 ? vivid + (1 - vivid) * (bright - 1) : vivid * bright;
    }
}
