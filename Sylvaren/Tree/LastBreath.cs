using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// the magic left in a tree comes out of its broken heart
static class LastBreath
{
    const int Every = 80, Moments = 90, Burst = 70;

    public static void Begin(ICoreClientAPI capi, BlockEntityHeart heart)
    {
        var side = heart.Side.Normalf;
        var middle = new Vec3d();
        int count = 0;
        foreach (var part in heart.Blocks)
        {
            middle.Add(part.X + 0.5, part.InternalY + 0.5, part.Z + 0.5);
            count++;
        }
        middle.Mul(1.0 / count);
        float half = heart.Width * 0.4f, across = Math.Abs(side.Z) * half, along = Math.Abs(side.X) * half;
        var from = middle.AddCopy(-across, -half, -along);
        var to = middle.AddCopy(across, half, along);
        int color = ColorUtil.ToRgba(220, Shine(heart.Tint[0]), Shine(heart.Tint[1]), Shine(heart.Tint[2]));

        Let(Burst * heart.Width, 1.8f, 2.6f);
        int left = Moments;
        long ticking = 0;
        ticking = capi.Event.RegisterGameTickListener(_ =>
        {
            // fewer and fewer
            float strength = (float)left / Moments;
            if (capi.World.Rand.NextDouble() < strength) Let(1 + (int)(heart.Width * 3 * strength), 0.5f, 3.5f);
            if (--left <= 0) capi.Event.UnregisterGameTickListener(ticking);
        }, Every);

        void Let(int many, float push, float life) => capi.World.SpawnParticles(new SimpleParticleProperties(many * 0.8f, many, color, from, to,
            new(side.X * push - 0.35f, 0, side.Z * push - 0.35f), new(side.X * push + 0.35f, 0.9f, side.Z * push + 0.35f), life, -0.015f, 0.12f, 0.38f)
        {
            VertexFlags = 160,
            SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.1f),
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.QUADRATIC, -14),
            WindAffected = true,
            WindAffectednes = 0.3f,
        });
    }

    // paler than the leaves
    static int Shine(float tint) => (int)(255 * Math.Min(1, 0.3f + 0.7f * tint));
}
