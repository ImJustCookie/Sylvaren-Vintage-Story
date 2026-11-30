using System;
using System.Collections.Generic;

namespace Sylvaren.Core.Chalk;

public static class Hand
{
    public const double Bow = 0.12, Overshoot = 0.08;
    const int Steps = 8;

    public static int Seed(int a, int b, int c = 0) => unchecked(a * 73856093 ^ b * 19349663 ^ c * 83492791);

    public static double Jitter(Random rng, double amount) => (rng.NextDouble() * 2 - 1) * amount;

    public static IEnumerable<(double X, double Y)> Stroke((double X, double Y) from, (double X, double Y) to, int seed)
    {
        var rng = new Random(seed);
        double dx = to.X - from.X, dy = to.Y - from.Y;
        double start = Jitter(rng, Overshoot), end = 1 + Jitter(rng, Overshoot), bow = Jitter(rng, Bow);
        double bendX = (from.X + to.X) / 2 - dy * bow, bendY = (from.Y + to.Y) / 2 + dx * bow;
        for (int i = 0; i <= Steps; i++)
        {
            double t = start + (end - start) * i / Steps, u = 1 - t;
            yield return (u * u * from.X + 2 * u * t * bendX + t * t * to.X, u * u * from.Y + 2 * u * t * bendY + t * t * to.Y);
        }
    }
}
