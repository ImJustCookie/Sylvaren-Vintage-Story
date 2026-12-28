using System;

namespace Sylvaren.Core.Trees;

// death leaves a broken heart as one wave: the light, the ground, the leaves and the motes all go by it
public static class DeathWave
{
    public static int Reach(int height) => 2 + height * 2 / 3;

    public static float Seconds(int height) => 1.4f + 0.035f * height;

    // in blocks: it bursts out and slows down
    public static float Front(float seconds, int height)
    {
        float left = 1 - Math.Clamp(seconds / Seconds(height), 0, 1);
        return Reach(height) * (1 - left * left);
    }

    // when it comes to a place, 0 at the foot, 1 at the edge
    public static float When(float far, int height) => Seconds(height) * (1 - MathF.Sqrt(1 - Math.Clamp(far, 0, 1)));

    // 1 as it leaves, 0 a moment after it stopped
    public static float Strength(float seconds, int height) => 1 - MathF.Pow(Math.Clamp(seconds / (Seconds(height) + Fading), 0, 1), 3);

    public const float Fading = 0.9f;
}
