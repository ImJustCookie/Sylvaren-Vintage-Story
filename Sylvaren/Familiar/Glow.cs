using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Glow : IDisposable
{
    const float Every = 0.15f;
    const float WeatherEvery = 1f;
    const float WetEvery = 3f;
    const int Burst = 20;

    readonly IWorldAccessor world;
    readonly Spirit spirit;
    readonly Entity lit;
    readonly float spread;
    readonly SimpleParticleProperties motes;
    readonly SimpleParticleProperties steam = Steam();
    readonly ILoadedSound? idle;
    readonly byte[]? light;
    readonly byte[]? dim;
    float wait, weatherWait, wetWait;
    bool wet, under, rained;

    public bool Wet => wet;

    public Glow(ICoreClientAPI capi, Spirit spirit, Entity lit, float spread)
    {
        world = capi.World;
        this.spirit = spirit;
        this.lit = lit;
        this.spread = spread * spirit.Spread;
        motes = spirit.Motes();
        if (spirit.Idle != null)
            idle = capi.World.LoadSound(new SoundParams(spirit.Idle) { ShouldLoop = true, DisposeOnFinish = false, Position = lit.Pos.XYZ.ToVec3f(), Range = 12, Volume = 0.35f });
        idle?.Start();
        light = spirit.Light;
        dim = spirit.PutOutByWater && light != null ? [light[0], light[1], (byte)(light[2] / 3)] : light;
    }

    // the light is set every tick so nothing else can leave it wrong
    public void Tick(float dt, Vec3d at, bool inWater, bool deep, bool shown)
    {
        lit.LightHsv = under ? dim : light;
        idle?.SetPosition((float)at.X, (float)at.Y, (float)at.Z);
        if ((weatherWait -= dt) <= 0)
        {
            weatherWait = WeatherEvery;
            rained = InRain(at.AsBlockPos);
            if (rained && !wet && world.Rand.NextDouble() < 0.3)
            {
                Play(spirit.Rain, at, 12, 0.5f);
                if (shown && spirit.PutOutByWater) Puff(at, 6);
            }
        }
        wetWait -= dt;
        if ((wait -= dt) > 0) return;
        wait = Every;
        Soak(at, inWater, deep, shown);
        float amount = wet ? spirit.InWater : rained ? spirit.InRain : spirit.OnLand;
        if (!shown || world.Rand.NextDouble() >= amount) return;
        Spawn(at, 1);
    }

    void Soak(Vec3d at, bool nowWet, bool nowUnder, bool shown)
    {
        int puff = 0;
        if (under && !nowUnder) puff = 16;
        if (nowWet && !wet)
        {
            wetWait = WetEvery;
            Play(spirit.Enter, at, 16, 1f);
            if (spirit.PutOutByWater) idle?.Stop();
            puff = 14;
        }
        else if (nowWet && wetWait <= 0)
        {
            wetWait = WetEvery;
            Play(spirit.Wet, at, 16, 0.7f);
            puff = 8;
        }
        else if (!nowWet && wet && spirit.PutOutByWater) idle?.Start();
        wet = nowWet;
        under = nowUnder;
        if (puff > 0 && shown && spirit.PutOutByWater) Puff(at, puff);
    }

    public void Fade(Vec3d at)
    {
        Play(spirit.Die, at, 16, 1f);
        if (spirit.PutOutByWater) Puff(at, 24);
        else Spawn(at, Burst);
    }

    void Spawn(Vec3d at, int amount)
    {
        motes.MinQuantity = amount;
        motes.MinPos.Set(at.X - spread / 2, at.Y, at.Z - spread / 2);
        motes.AddPos.Set(spread, 0.1 * spirit.Spread, spread);
        world.SpawnParticles(motes);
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
        idle?.Stop();
        idle?.Dispose();
    }

    static SimpleParticleProperties Steam() => new(2, 4, ColorUtil.ToRgba(150, 225, 225, 225), new Vec3d(), new Vec3d(), new Vec3f(-0.08f, 0.4f, -0.08f), new Vec3f(0.08f, 0.8f, 0.08f), 1.6f, -0.02f, 0.3f, 0.6f)
    {
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.4f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -100f),
    };
}
