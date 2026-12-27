using System;

namespace Sylvaren.Core.Trees;

// how an animal moves about: a penned one never gets far enough to count
public readonly record struct Trail(double X, double Z, double Roamed = double.NegativeInfinity)
{
    const double Far = 12;
    const double Days = 3;

    public Trail To(double x, double z, double day) =>
        Math.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z)) >= Far ? new(x, z, day) : this;

    public bool IsFree(double day) => day - Roamed <= Days;
}
