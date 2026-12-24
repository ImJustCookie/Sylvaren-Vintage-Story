using System;

namespace Sylvaren.Core.Circles;

// the opening left in the border until the circle is closed, one of eight sides
public static class Gap
{
    public const int Sides = 8;
    public const double Step = 2 * Math.PI / Sides, Half = Step / 2 * 0.875;
    // the border runs between the two rings
    public const double Radius = (Layout.OuterRing + Layout.InnerRing) / 2;

    public static int Facing(double dx, double dz) => ((int)Math.Round(Math.Atan2(dz, dx) / Step) % Sides + Sides) % Sides;

    public static double Centre(int side) => side * Step;

    // 0 at one end of the gap, 1 at the other; null off the border near the gap
    public static double? Along(int side, double x, double z, double slack)
    {
        double dx = x - Layout.Centre, dz = z - Layout.Centre;
        if (Math.Abs(Math.Sqrt(dx * dx + dz * dz) - Radius) > slack) return null;
        double off = Math.IEEERemainder(Math.Atan2(dz, dx) - Centre(side), 2 * Math.PI);
        double past = slack / Radius;
        if (Math.Abs(off) > Half + past) return null;
        return Math.Clamp((off + Half) / (2 * Half), 0, 1);
    }
}
