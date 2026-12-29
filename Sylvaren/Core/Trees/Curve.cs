namespace Sylvaren.Core.Trees;

static class Curve
{
    public static float Ease(float t) => t * t * (3 - 2 * t);

    public static float EaseWithin(float t) => Ease(Math.Clamp(t, 0, 1));

    public static float Knock(float t, float rise, float fall)
    {
        float x = t / (t < 0 ? rise : fall);
        return MathF.Exp(-x * x);
    }
}
