using System;

namespace Sylvaren.Core.Chalk;

public static class Hand
{
    public static int Seed(int a, int b, int c = 0) => unchecked(a * 73856093 ^ b * 19349663 ^ c * 83492791);

    public static double Jitter(Random rng, double amount) => (rng.NextDouble() * 2 - 1) * amount;
}
