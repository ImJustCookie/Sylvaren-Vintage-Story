namespace Sylvaren.Core.Trees;

public static class Pact
{
    public const int Beats = 3;
    public const float ArmIsIn = 1.2f, ArmIsOut = 6.5f, NameIsGiven = 6, LastBlow = 6.4f, MagicFades = 6.75f, Seconds = 7.8f;

    const float FirstBeat = 1.7f, Every = 1.45f, WriteFrom = 2, WriteFor = 3.8f;
    const float Rise = 0.16f, Fall = 0.55f, Snap = 0.3f;

    public static float BeatAt(int beat) => FirstBeat + beat * Every;

    public static float PulseUnderHand(float seconds)
    {
        float most = 0;
        for (int beat = 0; beat < Beats; beat++) most = Math.Max(most, Curve.Knock(seconds - BeatAt(beat), Rise, Fall) * (0.6f + 0.2f * beat));
        return most;
    }

    public static float ShareOfNameWritten(float seconds) => Math.Clamp((seconds - WriteFrom) / WriteFor, -1, 1);

    public static float MagicNearness(float seconds)
    {
        float come = Curve.EaseWithin((seconds - ArmIsIn) / 0.8f), name = Math.Max(0, ShareOfNameWritten(seconds));
        return Math.Max(come * (0.15f + 0.3f * name + 0.15f * PulseUnderHand(seconds)), Curve.EaseWithin((seconds - LastBlow + Snap) / Snap)) * (1 - Curve.EaseWithin((seconds - MagicFades) / (Seconds - MagicFades)));
    }

    public static float PulseOfLastBlow(float seconds) => Curve.Knock(seconds - LastBlow, Rise, Fall);
}
