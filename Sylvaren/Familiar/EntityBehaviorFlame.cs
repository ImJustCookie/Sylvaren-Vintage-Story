using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public class EntityBehaviorFlame(Entity entity) : EntityBehavior(entity)
{
    const float Every = 0.15f;
    const float StepEvery = 0.3f;

    // big at the body, shrinking and reddening as they rise
    readonly SimpleParticleProperties sparks = new(1, 2, 0, new Vec3d(), new Vec3d(), new Vec3f(-0.04f, 0.2f, -0.04f), new Vec3f(0.04f, 0.45f, 0.04f), 0.9f, -0.03f, 0.15f, 0.5f)
    {
        VertexFlags = 255,
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.45f),
        GreenEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -110f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -120f),
    };

    readonly SimpleParticleProperties steps = new(1, 1, 0, new Vec3d(), new Vec3d(), new Vec3f(), new Vec3f(), 2.5f, 0f, 0.08f, 0.14f)
    {
        VertexFlags = 255,
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.06f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -100f),
    };

    readonly Vec3d last = new();
    float wait;
    float stepWait;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        if (attributes["lightHsv"].AsArray<int>() is { Length: 3 } hsv) entity.LightHsv = hsv.Select(v => (byte)v).ToArray();
        if (attributes["sparkColor"].AsArray<int>() is { Length: 3 } rgb) sparks.Color = steps.Color = ColorUtil.ToRgba(255, rgb[0], rgb[1], rgb[2]);
    }

    public override void OnGameTick(float deltaTime)
    {
        if ((stepWait -= deltaTime) <= 0)
        {
            stepWait = StepEvery;
            Step();
        }
        if ((wait -= deltaTime) > 0) return;
        wait = Every;
        sparks.MinPos.Set(entity.Pos.X - 0.2, entity.Pos.Y + 0.1, entity.Pos.Z - 0.2);
        sparks.AddPos.Set(0.4, 0.1, 0.4);
        entity.World.SpawnParticles(sparks);
    }

    void Step()
    {
        bool moved = last.SquareDistanceTo(entity.Pos.X, entity.Pos.Y, entity.Pos.Z) > 0.01;
        last.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);
        if (!moved || !(entity.OnGround || entity.ClimbingOnFace != null)) return;
        steps.MinPos.Set(entity.Pos.X - 0.1, entity.Pos.Y + 0.02, entity.Pos.Z - 0.1);
        steps.AddPos.Set(0.2, 0, 0.2);
        entity.World.SpawnParticles(steps);
    }

    public override string PropertyName() => "sylvaren.flame";
}
