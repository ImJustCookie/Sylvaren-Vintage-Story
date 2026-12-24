using System;

namespace Sylvaren.Core.Spells;

public static class Breath
{
    public const double SpentPerSecond = 1000;

    public static double Back(double oxygen, double max, bool air, double seconds, double share) =>
        air || oxygen <= 0 ? oxygen : Math.Min(max, oxygen + SpentPerSecond * seconds * share);
}
