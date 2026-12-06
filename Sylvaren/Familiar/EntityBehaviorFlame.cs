using System;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public class EntityBehaviorFlame(Entity entity) : EntityBehavior(entity)
{
    const float Every = 0.15f;
    const float StepEvery = 0.3f;
    const float WeatherEvery = 1f;
    const float HissEvery = 3f;

    static readonly AssetLocation douse = new("game", "sounds/effect/extinguish1");
    static readonly AssetLocation sizzle = new("game", "sounds/sizzle");
    static readonly AssetLocation drop = new("game", "sounds/effect/extinguish2");
    static readonly AssetLocation burn = new("game", "sounds/held/torch-idle");

    // big at the body, shrinking and reddening as they rise
    readonly SimpleParticleProperties sparks = new(1, 2, 0, new Vec3d(), new Vec3d(), new Vec3f(-0.04f, 0.2f, -0.04f), new Vec3f(0.04f, 0.45f, 0.04f), 0.9f, -0.03f, 0.15f, 0.5f)
    {
        VertexFlags = 255,
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.45f),
        GreenEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -110f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -120f),
    };

    readonly SimpleParticleProperties steam = new(2, 4, ColorUtil.ToRgba(150, 225, 225, 225), new Vec3d(), new Vec3d(), new Vec3f(-0.08f, 0.4f, -0.08f), new Vec3f(0.08f, 0.8f, 0.08f), 1.6f, -0.02f, 0.3f, 0.6f)
    {
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.4f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -100f),
    };

    readonly Vec3d last = new();
    Footprints? prints;
    ILoadedSound? crackle;
    byte[]? light;
    byte[]? embers;
    float wait, stepWait, weatherWait, hissWait;
    bool wet, under, rained;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        if (attributes["lightHsv"].AsArray<int>() is { Length: 3 } hsv)
        {
            light = hsv.Select(v => (byte)v).ToArray();
            embers = [light[0], light[1], (byte)(light[2] / 3)];
            entity.LightHsv = light;
        }
        var rgb = attributes["sparkColor"].AsArray<int>() is { Length: 3 } c ? c : [255, 170, 40];
        sparks.Color = ColorUtil.ToRgba(255, rgb[0], rgb[1], rgb[2]);
        if (entity.Api is not ICoreClientAPI capi) return;
        prints = new Footprints(capi, rgb[0], rgb[1], rgb[2]);
        crackle = capi.World.LoadSound(new SoundParams(burn) { ShouldLoop = true, DisposeOnFinish = false, Position = entity.Pos.XYZ.ToVec3f(), Range = 12, Volume = 0.35f });
        crackle?.Start();
    }

    public override void OnGameTick(float deltaTime)
    {
        crackle?.SetPosition((float)entity.Pos.X, (float)entity.Pos.Y, (float)entity.Pos.Z);
        if ((weatherWait -= deltaTime) <= 0)
        {
            weatherWait = WeatherEvery;
            rained = InRain();
            if (rained && !wet && entity.World.Rand.NextDouble() < 0.3)
            {
                entity.World.PlaySoundAt(drop, entity, null, true, 12, 0.5f);
                Puff(6);
            }
        }
        if ((stepWait -= deltaTime) <= 0)
        {
            stepWait = StepEvery;
            Step();
        }
        hissWait -= deltaTime;
        if ((wait -= deltaTime) > 0) return;
        wait = Every;
        Douse();
        if (wet) return;
        if (rained && entity.World.Rand.NextDouble() < 0.5) return;
        sparks.MinPos.Set(entity.Pos.X - 0.2, entity.Pos.Y + 0.1, entity.Pos.Z - 0.2);
        sparks.AddPos.Set(0.4, 0.1, 0.4);
        entity.World.SpawnParticles(sparks);
    }

    void Douse()
    {
        bool nowWet = entity.FeetInLiquid && entity.World.BlockAccessor.GetBlock(entity.Pos.AsBlockPos, BlockLayersAccess.Fluid).LiquidCode == "water";
        bool nowUnder = nowWet && entity is EntityAgent { } agent && agent.IsEyesSubmerged();
        // light only swaps on going under / coming out
        if (nowUnder != under && light != null) entity.LightHsv = nowUnder ? embers : light;
        if (under && !nowUnder) Puff(16);
        if (nowWet && !wet)
        {
            hissWait = HissEvery;
            entity.World.PlaySoundAt(douse, entity, null, true, 16, 1f);
            crackle?.Stop();
            Puff(14);
        }
        else if (nowWet && hissWait <= 0)
        {
            hissWait = HissEvery;
            entity.World.PlaySoundAt(sizzle, entity, null, true, 16, 0.7f);
            Puff(8);
        }
        else if (!nowWet && wet) crackle?.Start();
        wet = nowWet;
        under = nowUnder;
    }

    void Step()
    {
        bool moved = last.SquareDistanceTo(entity.Pos.X, entity.Pos.Y, entity.Pos.Z) > 0.01;
        last.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        if (!moved || wet || prints == null) return;
        var rand = entity.World.Rand;
        double a = rand.NextDouble() * 0.2 - 0.1, b = rand.NextDouble() * 0.2 - 0.1;
        double x = entity.Pos.X, y = entity.Pos.Y, z = entity.Pos.Z;
        if (entity.ClimbingOnFace is { } wall)
        {
            var n = wall.Normald;
            // wall assumed on the block edge
            if (wall.Axis == EnumAxis.X) prints.Add(Math.Round(x + n.X * 0.3) - n.X * 0.01, y + 0.15 + a, z + b, wall);
            else prints.Add(x + b, y + 0.15 + a, Math.Round(z + n.Z * 0.3) - n.Z * 0.01, wall);
        }
        else if (entity.OnGround) prints.Add(x + a, y + 0.01, z + b, BlockFacing.UP);
    }

    void Puff(int amount)
    {
        steam.MinQuantity = amount;
        steam.AddQuantity = amount / 2f;
        steam.MinPos.Set(entity.Pos.X - 0.25, entity.Pos.Y + 0.1, entity.Pos.Z - 0.25);
        steam.AddPos.Set(0.5, 0.2, 0.5);
        entity.World.SpawnParticles(steam);
    }

    bool InRain()
    {
        var pos = entity.Pos.AsBlockPos;
        if (entity.World.BlockAccessor.GetRainMapHeightAt(pos.X, pos.Z) > pos.Y) return false;
        var climate = entity.World.BlockAccessor.GetClimateAt(pos, EnumGetClimateMode.NowValues);
        return climate != null && climate.Rainfall > 0.05f && climate.Temperature > 0;
    }

    public override void OnEntityDespawn(EntityDespawnData despawn)
    {
        prints?.Dispose();
        crackle?.Stop();
        crackle?.Dispose();
    }

    public override string PropertyName() => "sylvaren.flame";
}
