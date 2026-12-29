namespace Sylvaren.Core.Trees;

// what a player feels when their tree dies: three slow beats in the dark, each weaker
public static class Grief
{
    public const int Beats = 3;
    public const float Every = 1.7f, Seconds = Beats * Every + 1;

    // off their feet, on their knees, and up again
    const float Falls = 0.3f, Lands = 0.75f, Rises = 4.7f, Stands = 5.9f;

    const float Rise = 0.18f, Fall = 0.75f;

    // how dark it gets, 0 to 1
    public static float At(float seconds)
    {
        float dark = 0;
        for (int beat = 0; beat < Beats; beat++)
            dark = Math.Max(dark, Beat.Knock(seconds - beat * Every - 3 * Rise, Rise, Fall) * (1 - 0.2f * beat));
        return dark;
    }

    // how far down their eyes are, 0 to 1
    public static float Down(float seconds)
    {
        float fall = Math.Clamp((seconds - Falls) / (Lands - Falls), 0, 1), rise = Math.Clamp((seconds - Rises) / (Stands - Rises), 0, 1);
        return fall * fall * (1 - rise * rise * (3 - 2 * rise));
    }
}
