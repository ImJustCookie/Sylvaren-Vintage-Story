namespace Sylvaren.Core.Trees;

public static class Wilderness
{
    public const int LeastApart = 2500, LeastFromSpawn = 1250;

    public const int OneColumnIn = 40;

    const float Frozen = -19, Snowy = -14, Cold = 4, Warm = 14, Mild = 16, Hottest = 40;
    const float VeryDry = 0.22f, Dry = 0.35f, Savanna = 0.42f, Wet = 0.8f;
    const int Steep = 4, SteepInTheSnow = 8;

    static readonly (int Height, double Share)[] sizes = [(10, 0.08), (18, 0.24), (28, 0.36), (40, 0.24), (54, 0.065), (70, 0.015)];

    public static bool Suits(float temperature, float rain, int slope, bool isGround) =>
        isGround && slope <= (temperature < Snowy ? SteepInTheSnow : Steep) && temperature <= Hottest && ColorOf(temperature, rain) != null;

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
        Distance(at, spawn) >= LeastFromSpawn && others.All(other => Distance(at, other) >= LeastApart);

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
