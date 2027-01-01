using System.Numerics;

namespace Sylvaren.Core.Trees;

public sealed class FallingLeaf(double x, double y, double z, float phase, float spin, float speed = 1)
{
    const float LongestFall = 70, LongestLying = 7;

    float secondsLying = -1;

    public double X { get; private set; } = x;

    public double Y { get; private set; } = y;

    public double Z { get; private set; } = z;

    public float Age { get; private set; }

    public bool IsDown => secondsLying >= 0;

    public bool IsGone => secondsLying > LongestLying || Age > LongestFall;

    public float Size => Math.Min(1, Age * 3) * (IsDown ? Math.Clamp(LongestLying - secondsLying, 0, 1) : 1);

    public void Advance(float seconds, double windX, double windZ)
    {
        Age += seconds;
        if (IsDown)
        {
            secondsLying += seconds;
            return;
        }
        X += seconds * (0.45 * Math.Sin(Age * 1.5 + phase) + windX * 1.6);
        Z += seconds * (0.45 * Math.Cos(Age * 1.1 + phase * 2) + windZ * 1.6);
        Y -= seconds * speed * (1.1 + 0.35 * Math.Sin(Age * 3 + phase));
    }

    public void LandOn(double top) => (Y, secondsLying) = (top + 0.015, 0);

    public (Vector3 Across, Vector3 Along) Axes()
    {
        if (IsDown) return (new(MathF.Cos(phase), 0, MathF.Sin(phase)), new(-MathF.Sin(phase), 0, MathF.Cos(phase)));
        float turn = phase + Age * spin, tilt = 1.1f * MathF.Sin(Age * 1.9f + phase * 2), roll = Age * spin * 0.7f;
        var (st, ct) = MathF.SinCos(turn);
        var (si, ci) = MathF.SinCos(tilt);
        var (sr, cr) = MathF.SinCos(roll);
        return (new(ct * cr - st * si * sr, -ci * sr, st * cr + ct * si * sr), new(-st * ci, si, ct * ci));
    }
}
