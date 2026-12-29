namespace Sylvaren.Core.Circles;

public static class Gap
{
    public const int Sides = 8;
    public const double Step = 2 * Math.PI / Sides, Half = Step / 2 * 0.875;
    public const double RadiusOfBorder = (Layout.OuterRing + Layout.InnerRing) / 2;

    public static int Facing(double dx, double dz) => ((int)Math.Round(Math.Atan2(dz, dx) / Step) % Sides + Sides) % Sides;

    public static double Centre(int side) => side * Step;

    public static double? ShareAlong(int side, double x, double z, double slack)
    {
        double dx = x - Layout.Centre, dz = z - Layout.Centre;
        if (Math.Abs(Math.Sqrt(dx * dx + dz * dz) - RadiusOfBorder) > slack) return null;
        double off = Math.IEEERemainder(Math.Atan2(dz, dx) - Centre(side), 2 * Math.PI);
        double past = slack / RadiusOfBorder;
        if (Math.Abs(off) > Half + past) return null;
        return Math.Clamp((off + Half) / (2 * Half), 0, 1);
    }
}
