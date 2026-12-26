using System;

namespace Sylvaren.Core.Trees;

// light that leaves the top of the trunk like a heartbeat
public static class Beat
{
    public const float Seconds = 5.6f;

    // blocks the light crosses in one turn
    public const int Reach = 90;

    const float Rest = 0.25f, Rise = 0.7f;

    // how bright the leaves are, 0 to 1; turn 1 is turn 0 again
    public static float At(float turn)
    {
        float t = (turn - MathF.Floor(turn)) * Seconds, light = 0;
        for (float around = -Seconds; around <= Seconds; around += Seconds)
            light += Knock(t + around - 0.5f, 0.22f, 0.65f) + 0.55f * Knock(t + around - 1.35f, 0.25f, 0.9f);
        return Rest + Rise * Math.Min(1, light);
    }

    // quick to rise, slow to fall
    static float Knock(float t, float rise, float fall)
    {
        float x = t / (t < 0 ? rise : fall);
        return MathF.Exp(-x * x);
    }
}
