using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Sylvaren.Core.Trees;

public static class Cell
{
    public static IReadOnlyList<(int X, int Y, int Z)> Sides { get; } = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];

    public static (int X, int Y, int Z) Of(Vector3 at) => ((int)MathF.Floor(at.X), (int)MathF.Floor(at.Y), (int)MathF.Floor(at.Z));

    public static (int X, int Y, int Z) Beside((int X, int Y, int Z) cell, (int X, int Y, int Z) side) => (cell.X + side.X, cell.Y + side.Y, cell.Z + side.Z);

    public static IEnumerable<(int X, int Y, int Z)> Around((int X, int Y, int Z) cell) => Sides.Select(side => Beside(cell, side));
}
