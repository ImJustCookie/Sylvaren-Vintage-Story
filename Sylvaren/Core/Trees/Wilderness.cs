using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// where a wild tree may stand, and how big it is
public static class Wilderness
{
    // from one tree to the next, and from the middle of the world, in blocks
    public const int Apart = 2500, FromSpawn = 1250;

    // one chunk column in so many, where the land suits it
    public const int OneIn = 100;

    const float Cold = 4, Hot = 22, Dry = 0.35f;
    const int Steep = 4;

    static readonly (int Height, double Share)[] sizes = [(10, 0.08), (18, 0.24), (28, 0.36), (40, 0.24), (54, 0.065), (70, 0.015)];

    public static bool Suits(float temperature, float rain, int slope, bool isFertile) =>
        temperature is >= Cold and <= Hot && rain >= Dry && slope <= Steep && isFertile;

    public static bool IsFarEnough((int X, int Z) at, (int X, int Z) spawn, IEnumerable<(int X, int Z)> others) =>
        Distance(at, spawn) >= FromSpawn && others.All(other => Distance(at, other) >= Apart);

    // roll: 0 to 1
    public static int HeightOf(double roll)
    {
        foreach (var (height, share) in sizes)
        {
            if (roll < share) return height;
            roll -= share;
        }
        return sizes[^1].Height;
    }

    public static double Distance((int X, int Z) a, (int X, int Z) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));
}
