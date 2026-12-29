namespace Sylvaren.Core.Trees;

public static class DeathWave
{
    public static int Reach(int height) => 2 + height * 2 / 3;

    public static float Seconds(int height) => 1.4f + 0.035f * height;

    public static float BlocksReached(float seconds, int height)
    {
        float left = 1 - Math.Clamp(seconds / Seconds(height), 0, 1);
        return Reach(height) * (1 - left * left);
    }

    public static float SecondsToReach(float far, int height) => Seconds(height) * (1 - MathF.Sqrt(1 - Math.Clamp(far, 0, 1)));

    public static float Strength(float seconds, int height) => 1 - MathF.Pow(Math.Clamp(seconds / (Seconds(height) + Fading), 0, 1), 3);

    public const float Fading = 0.9f;
}
