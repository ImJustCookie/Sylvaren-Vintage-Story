namespace Sylvaren.Core.Trees;

public readonly record struct Trail(double X, double Z, double Roamed = double.NegativeInfinity)
{
    const double FarEnough = 12;
    const double DaysItCounts = 3;

    public Trail MovedTo(double x, double z, double day) =>
        Math.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z)) >= FarEnough ? new(x, z, day) : this;

    public bool IsFree(double day) => day - Roamed <= DaysItCounts;
}
