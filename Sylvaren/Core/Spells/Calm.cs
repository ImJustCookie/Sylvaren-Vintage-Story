using System;

namespace Sylvaren.Core.Spells;

public static class Calm
{
    public const double Range = 8;
    const double Slowing = 0.5;

    public static double Share(double here, double ours, double storm)
    {
        double without = here - ours;
        if (without >= 1) return 0;
        double place = Math.Min(1, without + storm);
        return (1 - place) * Slowing;
    }
}
