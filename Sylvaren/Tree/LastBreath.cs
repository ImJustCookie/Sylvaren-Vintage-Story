using System;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// what the players see of a tree that dies: magic out of its broken heart, and motes where the wave runs
public sealed class LastBreath
{
    const int Every = 25, Around = 100;
    const float PerBlock = 0.3f, Trickle = 5, Pale = 0.3f;

    readonly ICoreClientAPI capi;
    readonly HeartBroken heart;
    readonly Ripple ripple;
    readonly Random random = new();
    readonly Vec3i side;
    readonly int color;
    readonly long ticking;
    float seconds, front, owed;

    LastBreath(ICoreClientAPI capi, HeartBroken heart)
    {
        (this.capi, this.heart, side) = (capi, heart, BlockFacing.ALLFACES[heart.Side].Normali);
        color = ColorOf(BlockHeart.TintOf(capi.World, heart.Color));
        ripple = capi.ModLoader.GetModSystem<Ripple>();
        ripple.Burst(heart.Foot, heart.Height);
        capi.ModLoader.GetModSystem<LeafTint>().Wilt(heart.Foot);
        capi.ModLoader.GetModSystem<FallingLeaves>().Shower(heart.Foot, heart.Height);
        FromHeart(20 + 5 * heart.Height, 1.5f + heart.Height / 25f, 2.2f);
        ticking = capi.Event.RegisterGameTickListener(Pass, Every);
    }

    public static void Begin(ICoreClientAPI capi, HeartBroken heart)
    {
        if (heart.Side is < 0 or > 3 || capi.World.Player.Entity.Pos.DistanceTo(heart.Foot.ToVec3d()) > Around + heart.Height) return;
        _ = new LastBreath(capi, heart);
    }

    void Pass(float deltaTime)
    {
        seconds += deltaTime;
        float before = front, left = 1 - seconds / (DeathWave.Seconds(heart.Height) + Trickle);
        front = DeathWave.Front(seconds, heart.Height);
        for (owed += PerBlock * MathF.PI * (front * front - before * before); owed >= 1; owed--) OnWave(before + (front - before) * random.NextSingle());
        if (left <= 0) capi.Event.UnregisterGameTickListener(ticking);
        else if (random.NextSingle() < left) FromHeart(1 + (int)(heart.Width * 2 * left), 0.5f, 3);
    }

    // thrown up and outwards by the wave, then it sinks
    void OnWave(float far)
    {
        float turn = random.NextSingle() * MathF.Tau, x = MathF.Cos(turn), z = MathF.Sin(turn);
        if (ripple.GroundUnder(0.5f + x * far, 0.5f + z * far) is not { } up) return;
        var at = new Vec3d(heart.X + 0.5 + x * far, heart.Foot.InternalY + up + 0.1, heart.Z + 0.5 + z * far);
        Let(1, at, at.AddCopy(0.3, 0.2, 0.3), new(x * 1.6f - 0.3f, 1.1f, z * 1.6f - 0.3f), new(x * 1.6f + 0.3f, 2.6f, z * 1.6f + 0.3f), 1.7f, 0.12f);
    }

    void FromHeart(int many, float push, float life)
    {
        float half = heart.Width * 0.4f, across = Math.Abs(side.Z) * half, along = Math.Abs(side.X) * half, spread = 0.25f + push * 0.3f;
        var middle = new Vec3d(heart.AtX, heart.AtY, heart.AtZ);
        Let(many, middle.AddCopy(-across, -half, -along), middle.AddCopy(across, half, along),
            new(side.X * push - spread, -0.1f, side.Z * push - spread), new(side.X * push + spread, 0.4f + spread, side.Z * push + spread), life, -0.015f);
    }

    void Let(int many, Vec3d from, Vec3d to, Vec3f slowest, Vec3f fastest, float life, float weight) =>
        capi.World.SpawnParticles(new SimpleParticleProperties(many, many, color, from, to, slowest, fastest, life, weight, 0.12f, 0.36f)
        {
            VertexFlags = 160,
            SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.12f),
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -200 / life),
            WindAffected = true,
            WindAffectednes = 0.3f,
        });

    // paler than the leaves
    public static int ColorOf(float[] tint) => ColorUtil.ToRgba(220, Shine(tint[0]), Shine(tint[1]), Shine(tint[2]));

    static int Shine(float tint) => (int)(255 * Math.Min(1, Pale + (1 - Pale) * tint));
}
