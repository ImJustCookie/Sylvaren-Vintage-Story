using System;

namespace Sylvaren.Core.Trees;

// what follows the cut, in seconds: the arm goes in, the tree beats and writes the name, its magic comes over
public static class Pact
{
    public const int Beats = 3;
    public const float In = 1.2f, Out = 6.5f, Given = 6, Last = 6.4f, Leaves = 6.75f, Seconds = 7.8f;

    const float First = 1.7f, Every = 1.45f, WriteFrom = 2, WriteFor = 3.8f;
    const float Rise = 0.16f, Fall = 0.55f, Snap = 0.3f;

    public static float BeatAt(int beat) => First + beat * Every;

    // the tree under the hand, 0 to 1: each beat is stronger
    public static float Pulse(float seconds)
    {
        float most = 0;
        for (int beat = 0; beat < Beats; beat++) most = Math.Max(most, Knock(seconds - BeatAt(beat), Rise, Fall) * (0.6f + 0.2f * beat));
        return most;
    }

    // how much of the name is there, under 0 before it starts
    public static float Written(float seconds) => Math.Clamp((seconds - WriteFrom) / WriteFor, -1, 1);

    // how near its magic is, from the edges of the player's sight: a little more with each beat, 1 at the last blow, then gone
    public static float Near(float seconds)
    {
        float come = Ease((seconds - In) / 0.8f), name = Math.Max(0, Written(seconds));
        return Math.Max(come * (0.15f + 0.3f * name + 0.15f * Pulse(seconds)), Ease((seconds - Last + Snap) / Snap)) * (1 - Ease((seconds - Leaves) / (Seconds - Leaves)));
    }

    public static float Blow(float seconds) => Knock(seconds - Last, Rise, Fall);

    static float Ease(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);

    static float Knock(float t, float rise, float fall)
    {
        float x = t / (t < 0 ? rise : fall);
        return MathF.Exp(-x * x);
    }
}
