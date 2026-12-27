using System;

namespace Sylvaren.Core.Trees;

// a cutting takes for sure where a little nature grows, seldom on bare land
public static class Cutting
{
    public const double DaysToRoot = 3;

    const int EnoughPoints = 20;
    const double OnBareLand = 0.1;

    public static double Chance(Grove garden) => OnBareLand + (1 - OnBareLand) * Math.Min(1, (double)garden.Richness / EnoughPoints);
}
