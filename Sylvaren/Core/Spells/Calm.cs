using System;

namespace Sylvaren.Core.Spells;

public static class Calm
{
    public static double Share(double here, double ours, double storm, double slowing)
    {
        double without = here - ours;
        if (without >= 1) return 0;
        double place = Math.Min(1, without + storm);
        return (1 - place) * slowing;
    }
}
