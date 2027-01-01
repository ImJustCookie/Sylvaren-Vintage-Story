namespace Sylvaren.Core.Trees;

public static class Beat
{
    public const float Seconds = 5.6f;

    public const int BlocksPerTurn = 90;

    const float Rest = 0.25f, Rise = 0.7f;

    public static float BrightnessAt(float turn)
    {
        float t = (turn - MathF.Floor(turn)) * Seconds, light = 0;
        for (float around = -Seconds; around <= Seconds; around += Seconds)
            light += Curve.Knock(t + around - 0.5f, 0.22f, 0.65f) + 0.55f * Curve.Knock(t + around - 1.35f, 0.25f, 0.9f);
        return Rest + Rise * Math.Min(1, light);
    }
}
