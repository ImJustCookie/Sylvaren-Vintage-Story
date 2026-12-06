using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Fire : IDisposable
{
    const float Every = 0.15f;
    const float WeatherEvery = 1f;
    const float HissEvery = 3f;

    readonly IWorldAccessor world;
    readonly Flame flame;
    readonly Entity lit;
    readonly float spread;
    readonly SimpleParticleProperties sparks = Sparks();
    readonly SimpleParticleProperties steam = Steam();
    readonly ILoadedSound? crackle;
    readonly byte[]? light;
    readonly byte[]? embers;
    float wait, weatherWait, hissWait;
    bool wet, under, rained;

    public bool Wet => wet;

    public Fire(ICoreClientAPI capi, Flame flame, Entity lit, float spread)
    {
        world = capi.World;
        this.flame = flame;
        this.lit = lit;
        this.spread = spread;
        sparks.Color = ColorUtil.ToRgba(255, flame.Color[0], flame.Color[1], flame.Color[2]);
        if (flame.Burn != null)
            crackle = capi.World.LoadSound(new SoundParams(flame.Burn) { ShouldLoop = true, DisposeOnFinish = false, Position = lit.Pos.XYZ.ToVec3f(), Range = 12, Volume = 0.35f });
        crackle?.Start();
        light = flame.Light;
        if (light != null) embers = [light[0], light[1], (byte)(light[2] / 3)];
    }

    // the light is set every tick so nothing else can leave it wrong
    public void Tick(float dt, Vec3d at, bool inWater, bool deep, bool shown)
    {
        lit.LightHsv = under ? embers : light;
        crackle?.SetPosition((float)at.X, (float)at.Y, (float)at.Z);
        if ((weatherWait -= dt) <= 0)
        {
            weatherWait = WeatherEvery;
            rained = InRain(at.AsBlockPos);
            if (rained && !wet && world.Rand.NextDouble() < 0.3)
            {
                Play(flame.Drip, at, 12, 0.5f);
                if (shown) Puff(at, 6);
            }
        }
        hissWait -= dt;
        if ((wait -= dt) > 0) return;
        wait = Every;
        Douse(at, inWater, deep, shown);
        if (wet || !shown || (rained && world.Rand.NextDouble() < 0.5)) return;
        sparks.MinPos.Set(at.X - spread / 2, at.Y, at.Z - spread / 2);
        sparks.AddPos.Set(spread, 0.1, spread);
        world.SpawnParticles(sparks);
    }

    void Douse(Vec3d at, bool nowWet, bool nowUnder, bool shown)
    {
        int puff = 0;
        if (under && !nowUnder) puff = 16;
        if (nowWet && !wet)
        {
            hissWait = HissEvery;
            Play(flame.Doused, at, 16, 1f);
            crackle?.Stop();
            puff = 14;
        }
        else if (nowWet && hissWait <= 0)
        {
            hissWait = HissEvery;
            Play(flame.Sizzle, at, 16, 0.7f);
            puff = 8;
        }
        else if (!nowWet && wet) crackle?.Start();
        wet = nowWet;
        under = nowUnder;
        if (puff > 0 && shown) Puff(at, puff);
    }

    public void Snuff(Vec3d at)
    {
        Play(flame.Doused, at, 16, 1f);
        Puff(at, 24);
    }

    void Play(AssetLocation? sound, Vec3d at, float range, float volume)
    {
        if (sound != null) world.PlaySoundAt(sound, at.X, at.Y, at.Z, null, true, range, volume);
    }

    void Puff(Vec3d at, int amount)
    {
        steam.MinQuantity = amount;
        steam.AddQuantity = amount / 2f;
        steam.MinPos.Set(at.X - 0.25, at.Y, at.Z - 0.25);
        steam.AddPos.Set(0.5, 0.2, 0.5);
        world.SpawnParticles(steam);
    }

    bool InRain(BlockPos pos)
    {
        if (world.BlockAccessor.GetRainMapHeightAt(pos.X, pos.Z) > pos.Y) return false;
        var climate = world.BlockAccessor.GetClimateAt(pos, EnumGetClimateMode.NowValues);
        return climate != null && climate.Rainfall > 0.05f && climate.Temperature > 0;
    }

    public void Dispose()
    {
        crackle?.Stop();
        crackle?.Dispose();
    }

    static SimpleParticleProperties Steam() => new(2, 4, ColorUtil.ToRgba(150, 225, 225, 225), new Vec3d(), new Vec3d(), new Vec3f(-0.08f, 0.4f, -0.08f), new Vec3f(0.08f, 0.8f, 0.08f), 1.6f, -0.02f, 0.3f, 0.6f)
    {
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.4f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -100f),
    };

    static SimpleParticleProperties Sparks() => new(1, 2, 0, new Vec3d(), new Vec3d(), new Vec3f(-0.04f, 0.2f, -0.04f), new Vec3f(0.04f, 0.45f, 0.04f), 0.9f, -0.03f, 0.15f, 0.5f)
    {
        VertexFlags = 255,
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.45f),
        RedEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -30f),
        GreenEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -150f),
        BlueEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -80f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -120f),
    };
}
