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
    const float StepEvery = 0.15f;
    const float WeatherEvery = 1f;

    public const float HissEvery = 3f;
    public static readonly AssetLocation Doused = new("game", "sounds/effect/extinguish1");
    public static readonly AssetLocation Sizzle = new("game", "sounds/sizzle");
    public static readonly AssetLocation Drop = new("game", "sounds/effect/extinguish2");
    public static readonly AssetLocation Burn = new("game", "sounds/held/torch-idle");

    readonly SimpleParticleProperties sparks = Sparks();

    readonly SimpleParticleProperties steam = Steam();

    readonly Vec3d last = new();
    readonly Vec3d spot = new();
    readonly Vec3d heading = new();
    readonly Vec3d normal = new();
    readonly Vec3d side = new();
    Footprints? prints;
    ILoadedSound? crackle;
    byte[]? light;
    byte[]? embers;
    float wait, stepWait, weatherWait, hissWait;
    bool wet, under, rained, leftFoot;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        if (attributes["lightHsv"].AsArray<int>() is { Length: 3 } hsv)
        {
            light = hsv.Select(v => (byte)v).ToArray();
            embers = Embers(light);
            entity.LightHsv = light;
        }
        var rgb = attributes["sparkColor"].AsArray<int>() is { Length: 3 } c ? c : [255, 170, 40];
        sparks.Color = ColorUtil.ToRgba(255, rgb[0], rgb[1], rgb[2]);
        if (entity.Api is not ICoreClientAPI capi) return;
        prints = new Footprints(capi, rgb[0], rgb[1], rgb[2]);
        crackle = capi.World.LoadSound(new SoundParams(Burn) { ShouldLoop = true, DisposeOnFinish = false, Position = entity.Pos.XYZ.ToVec3f(), Range = 12, Volume = 0.35f });
        crackle?.Start();
    }

    public override void OnGameTick(float deltaTime)
    {
        crackle?.SetPosition((float)entity.Pos.X, (float)entity.Pos.Y, (float)entity.Pos.Z);
        if ((weatherWait -= deltaTime) <= 0)
        {
            weatherWait = WeatherEvery;
            rained = InRain(entity.World, entity.Pos.AsBlockPos);
            if (rained && !wet && entity.World.Rand.NextDouble() < 0.3)
            {
                entity.World.PlaySoundAt(Drop, entity, null, true, 12, 0.5f);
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
        bool nowWet = entity.FeetInLiquid && IsWater(entity.World, entity.Pos.AsBlockPos);
        bool nowUnder = nowWet && entity is EntityAgent { } agent && agent.IsEyesSubmerged();
        // light only swaps on going under / coming out
        if (nowUnder != under && light != null) entity.LightHsv = nowUnder ? embers : light;
        if (under && !nowUnder) Puff(16);
        if (nowWet && !wet)
        {
            hissWait = HissEvery;
            entity.World.PlaySoundAt(Doused, entity, null, true, 16, 1f);
            crackle?.Stop();
            Puff(14);
        }
        else if (nowWet && hissWait <= 0)
        {
            hissWait = HissEvery;
            entity.World.PlaySoundAt(Sizzle, entity, null, true, 16, 0.7f);
            Puff(8);
        }
        else if (!nowWet && wet) crackle?.Start();
        wet = nowWet;
        under = nowUnder;
    }

    void Step()
    {
        heading.Set(entity.Pos.X - last.X, entity.Pos.Y - last.Y, entity.Pos.Z - last.Z);
        double d = heading.LengthSq();
        // printed where it stood last step so the trail stays behind it
        spot.Set(last);
        last.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        if (d < 0.0025 || d > 1 || wet || prints == null) return;
        if (entity.ClimbingOnFace is { } wall)
        {
            normal.Set(wall.Normald);
            // wall assumed on the block edge
            if (wall.Axis == EnumAxis.X) spot.X = Math.Round(spot.X + normal.X * 0.3) - normal.X * 0.01;
            else spot.Z = Math.Round(spot.Z + normal.Z * 0.3) - normal.Z * 0.01;
            spot.Y += 0.15;
        }
        else if (entity.OnGround)
        {
            normal.Set(0, 1, 0);
            spot.Y += 0.01;
            float yaw = entity is EntityAgent agent ? agent.BodyYaw : entity.Pos.Yaw;
            heading.Set(Math.Sin(yaw), 0, Math.Cos(yaw));
        }
        else return;
        double along = heading.Dot(normal);
        heading.Add(-normal.X * along, -normal.Y * along, -normal.Z * along);
        if (heading.LengthSq() < 0.0001) return;
        heading.Normalize();
        side.Cross(normal, heading);
        leftFoot = !leftFoot;
        double foot = leftFoot ? 0.12 : -0.12;
        spot.Add(side.X * foot, side.Y * foot, side.Z * foot);
        prints.Add(spot, heading, normal, !leftFoot);
    }

    void Puff(int amount) => Puff(entity.World, steam, entity.Pos.X, entity.Pos.Y + 0.1, entity.Pos.Z, amount);

    public static void Puff(IWorldAccessor world, SimpleParticleProperties steam, double x, double y, double z, int amount)
    {
        steam.MinQuantity = amount;
        steam.AddQuantity = amount / 2f;
        steam.MinPos.Set(x - 0.25, y, z - 0.25);
        steam.AddPos.Set(0.5, 0.2, 0.5);
        world.SpawnParticles(steam);
    }

    public static bool InRain(IWorldAccessor world, BlockPos pos)
    {
        if (world.BlockAccessor.GetRainMapHeightAt(pos.X, pos.Z) > pos.Y) return false;
        var climate = world.BlockAccessor.GetClimateAt(pos, EnumGetClimateMode.NowValues);
        return climate != null && climate.Rainfall > 0.05f && climate.Temperature > 0;
    }

    public static bool IsWater(IWorldAccessor world, BlockPos pos) => world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid).LiquidCode is "water" or "saltwater" or "boilingwater";

    public static byte[] Embers(byte[] light) => [light[0], light[1], (byte)(light[2] / 3)];

    public static SimpleParticleProperties Steam() => new(2, 4, ColorUtil.ToRgba(150, 225, 225, 225), new Vec3d(), new Vec3d(), new Vec3f(-0.08f, 0.4f, -0.08f), new Vec3f(0.08f, 0.8f, 0.08f), 1.6f, -0.02f, 0.3f, 0.6f)
    {
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.4f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -100f),
    };

    public override void OnEntityDespawn(EntityDespawnData despawn)
    {
        if (despawn?.Reason == EnumDespawnReason.Removed && entity.Api is ICoreClientAPI capi
            && capi.World.PlayerByUid(entity.WatchedAttributes.GetString("guardedPlayerUid"))?.Entity is { } owner)
            Perch.Linger(capi, owner, light);
        prints?.Dispose();
        crackle?.Stop();
        crackle?.Dispose();
    }

    // big at the body, shrinking and reddening as they rise
    public static SimpleParticleProperties Sparks() => new(1, 2, 0, new Vec3d(), new Vec3d(), new Vec3f(-0.04f, 0.2f, -0.04f), new Vec3f(0.04f, 0.45f, 0.04f), 0.9f, -0.03f, 0.15f, 0.5f)
    {
        VertexFlags = 255,
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.45f),
        GreenEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -110f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -120f),
    };

    public override string PropertyName() => "sylvaren.flame";
}
