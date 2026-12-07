using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public class EntityBehaviorSpirit(Entity entity) : EntityBehavior(entity)
{
    const float StepEvery = 0.15f;

    readonly Vec3d at = new();
    readonly Vec3d last = new();
    readonly Vec3d spot = new();
    readonly Vec3d heading = new();
    readonly Vec3d normal = new();
    readonly Vec3d side = new();
    Spirit? spirit;
    Glow? glow;
    Footprints? prints;
    float stepWait;
    bool leftFoot;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        if (entity.Api is not ICoreClientAPI capi) return;
        spirit = Spirit.From(attributes);
        glow = new Glow(capi, spirit, entity, 0.4f);
        prints = new Footprints(capi, spirit.PrintHot, spirit.PrintCold, spirit.PrintOpacity);
    }

    public override void OnGameTick(float deltaTime)
    {
        if (spirit == null || glow == null) return;
        bool wet = entity.FeetInLiquid && spirit.InWaterAt(entity.World, entity.Pos.AsBlockPos);
        bool deep = wet && entity is EntityAgent agent && agent.IsEyesSubmerged();
        at.Set(entity.Pos.X, entity.Pos.Y + 0.1, entity.Pos.Z);
        glow.Tick(deltaTime, at, wet, deep, true);
        if ((stepWait -= deltaTime) > 0) return;
        stepWait = StepEvery;
        Step(glow.Wet);
    }

    void Step(bool wet)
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

    public override void OnEntityDespawn(EntityDespawnData despawn)
    {
        if (despawn?.Reason == EnumDespawnReason.Removed && entity.Api is ICoreClientAPI capi
            && capi.World.PlayerByUid(entity.WatchedAttributes.GetString("guardedPlayerUid"))?.Entity is { } owner)
            Perch.Linger(capi, owner, spirit?.Light);
        if (despawn?.Reason == EnumDespawnReason.Death) glow?.Fade(at);
        prints?.Dispose();
        glow?.Dispose();
    }

    public override string PropertyName() => "sylvaren.spirit";
}
