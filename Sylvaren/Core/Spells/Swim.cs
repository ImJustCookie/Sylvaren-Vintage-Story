using System;

namespace Sylvaren.Core.Spells;

public static class Swim
{
    public const double Level = 0.3;

    // across: straight in at one pace until near; up and down: keeps level with the caster
    public static (double X, double Y, double Z) Toward(double dx, double dy, double dz, double near, double speed)
    {
        double across = Math.Sqrt(dx * dx + dz * dz);
        double k = across <= near ? 0 : speed / across;
        double y = Math.Abs(dy) <= Level ? 0 : Math.Clamp(dy, -1, 1) * speed;
        return (dx * k, y, dz * k);
    }
}
