namespace Sylvaren.Core.Trees;

public static class LeafShade
{
    const float DullestWhenEmpty = 0.6f;

    const int VigourSteps = 4;

    public static float VigourOf(float full) => MathF.Round(Math.Clamp(full, 0, 1) * VigourSteps) / VigourSteps;

    public static float At(int x, int y, int z, float up = 0.5f, float aside = 0.5f, float vigour = 1)
    {
        float patch = 0.65f * Smooth(x / 7f, y / 5f, z / 7f, 1) + 0.35f * Smooth(x / 3f, y / 2.5f, z / 3f, 2);
        return (DullestWhenEmpty + (1 - DullestWhenEmpty) * vigour) * Math.Clamp(0.16f + 0.5f * up + 0.16f * aside + 0.9f * (patch - 0.5f) + 0.1f * (Cell.Noise(0, x, y, z, 3) - 0.5f), 0, 1);
    }

    static float Smooth(float x, float y, float z, int salt)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y), k = (int)MathF.Floor(z);
        float a = Curve.Ease(x - i), b = Curve.Ease(y - j), c = Curve.Ease(z - k);
        return Mix(Mix(Row(j, k), Row(j + 1, k), b), Mix(Row(j, k + 1), Row(j + 1, k + 1), b), c);

        float Row(int y, int z) => Mix(Cell.Noise(0, i, y, z, salt), Cell.Noise(0, i + 1, y, z, salt), a);
    }

    static float Mix(float a, float b, float t) => a + (b - a) * t;
}
