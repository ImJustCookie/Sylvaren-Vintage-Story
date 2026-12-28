using System;

namespace Sylvaren.Core.Book;

// the plum of the book turned to the colour of a tree, never lighter nor brighter than it was
public static class Dye
{
    public static (double R, double G, double B) Of((double R, double G, double B) plum, (double R, double G, double B) tint)
    {
        double by = Math.Min(Light(plum) / Math.Max(0.01, Light(tint)), Brightest(plum) / Math.Max(0.01, Brightest(tint)));
        return (tint.R * by, tint.G * by, tint.B * by);
    }

    public static double Light((double R, double G, double B) c) => 0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B;

    public static double Brightest((double R, double G, double B) c) => Math.Max(c.R, Math.Max(c.G, c.B));
}
