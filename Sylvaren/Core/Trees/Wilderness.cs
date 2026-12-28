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
    public const int OneIn = 40;

    // on average over the year; the snow stays under Snowy
    const float Frozen = -19, Snowy = -14, Cold = 4, Warm = 14, Mild = 16, Hottest = 40;
    const float VeryDry = 0.22f, Dry = 0.35f, Savanna = 0.42f, Wet = 0.8f;
    const int Steep = 4, SteepInTheSnow = 8;

    static readonly (int Height, double Share)[] sizes = [(10, 0.08), (18, 0.24), (28, 0.36), (40, 0.24), (54, 0.065), (70, 0.015)];

    public static bool Suits(float temperature, float rain, int slope, bool isGround) =>
        isGround && slope <= (temperature < Snowy ? SteepInTheSnow : Steep) && temperature <= Hottest && ColorOf(temperature, rain) != null;

    // one for each land, null where none grows
    public static string? ColorOf(float temperature, float rain) => (temperature, rain) switch
    {
        ( < Frozen, _) => "silver",
        ( < Snowy, _) => "night",
        ( < Cold, _) => "yew",
        ( >= Warm, < VeryDry) => "bone",
        ( >= Warm, < Savanna) => "blood",
        (_, < Dry) => null,
        ( < Mild, >= Wet) => "birch",
        _ => "oak",
    };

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
