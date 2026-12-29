using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Trees;

// a dead crown thins out everywhere at once, by tufts: the outer leaves first, the twigs that bore them last
public static class Shedding
{
    const float Starts = 0.04f, Lasts = 0.66f, Thin = 0.08f, Thinner = 0.2f;
    const float Tuft = 4.5f;

    public static float Seconds(int height) => 4 + 0.1f * height;

    // each leaf comes twice: when it gets thin and when it is gone
    public static IReadOnlyList<((int X, int Y, int Z) At, float When, bool IsGone)> Of(Wood wood, Leaves leaves, int seed, int height)
    {
        var all = leaves.Blocks.Concat(wood.Twigs).Distinct().OrderBy(at => Hold(wood, leaves, seed, at)).ThenBy(at => at).ToList();
        var steps = new List<((int X, int Y, int Z) At, float When, bool IsGone)>(all.Count * 2);
        for (int n = 0; n < all.Count; n++)
        {
            var at = all[n];
            float far = MathF.Sqrt(at.X * at.X + at.Z * at.Z) / DeathWave.Reach(height), whole = Seconds(height);
            float thin = Math.Max(DeathWave.When(far, height), whole * (Starts + Lasts * n / all.Count));
            steps.Add((at, thin, false));
            steps.Add((at, thin + whole * (Thin + Thinner * Cell.Noise(seed, at.X, at.Y, at.Z, 11)), true));
        }
        return [.. steps.OrderBy(step => step.When)];
    }

    // how long it holds on
    static float Hold(Wood wood, Leaves leaves, int seed, (int X, int Y, int Z) at)
    {
        float tuft = (Cell.Smooth(seed, at.X / Tuft, at.Z / Tuft, 7) + Cell.Smooth(seed, at.X / Tuft, at.Y / Tuft, 8) + Cell.Smooth(seed, at.Z / Tuft, at.Y / Tuft, 9)) / 3;
        float covered = Cell.Around(at).Count(near => leaves.Blocks.Contains(near) || wood.Twigs.Contains(near)) / 6f;
        return tuft + 0.35f * Cell.Noise(seed, at.X, at.Y, at.Z, 10) + 0.3f * covered + (wood.Twigs.Contains(at) ? 0.6f : 0);
    }
}
