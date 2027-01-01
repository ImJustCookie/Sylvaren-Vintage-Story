namespace Sylvaren.Core.Book;

public static class Dye
{
    const double WeakestSaturation = 0.42, WeakestMark = 0.3;

    public static (double R, double G, double B) Of((double R, double G, double B) plum, (double R, double G, double B) tint)
    {
        tint = Deepened(tint);
        double by = Math.Min(Light(plum) / Math.Max(0.01, Light(tint)), Brightest(plum) / Math.Max(0.01, Brightest(tint)));
        return (tint.R * by, tint.G * by, tint.B * by);
    }

    static (double R, double G, double B) Deepened((double R, double G, double B) c)
    {
        double most = Brightest(c), strength = Strength(c);
        if (strength <= 0 || strength >= WeakestSaturation) return c;
        double by = WeakestSaturation / strength;
        return (most - (most - c.R) * by, most - (most - c.G) * by, most - (most - c.B) * by);
    }

    // greys stay as they were drawn
    public static (double R, double G, double B) OfMark((double R, double G, double B) drawn, (double R, double G, double B) tint) => Strength(drawn) < WeakestMark ? drawn : Of(drawn, tint);

    static double Strength((double R, double G, double B) c) => (Brightest(c) - Math.Min(c.R, Math.Min(c.G, c.B))) / Math.Max(0.01, Brightest(c));

    public static double Light((double R, double G, double B) c) => 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;

    public static double Brightest((double R, double G, double B) c) => Math.Max(c.R, Math.Max(c.G, c.B));
}
