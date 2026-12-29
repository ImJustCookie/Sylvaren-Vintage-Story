namespace Sylvaren.Core.Spells;

public static class Calm
{
    public static double Share(double here, double storm, double slowing)
    {
        if (here >= 1) return 0;
        return (1 - Math.Min(1, here + storm)) * slowing;
    }
}
