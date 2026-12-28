using System;

namespace Sylvaren.Core.Trees;

public static class Pain
{
    const float Kept = 1;

    // it hurts, it never kills
    public static float Of(float health, float much) => Math.Clamp(health - Kept, 0, much);
}
