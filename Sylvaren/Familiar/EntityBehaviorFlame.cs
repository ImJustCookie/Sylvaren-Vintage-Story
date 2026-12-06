using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public class EntityBehaviorFlame(Entity entity) : EntityBehavior(entity)
{
    const float Every = 0.15f;

    readonly SimpleParticleProperties sparks = new(1, 2, 0, new Vec3d(), new Vec3d(), new Vec3f(-0.05f, 0.15f, -0.05f), new Vec3f(0.05f, 0.4f, 0.05f), 0.8f, -0.02f, 0.1f, 0.25f)
    {
        VertexFlags = 255,
        SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.2f),
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -200f),
    };

    float wait;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        if (attributes["lightHsv"].AsArray<int>() is { Length: 3 } hsv) entity.LightHsv = hsv.Select(v => (byte)v).ToArray();
        if (attributes["sparkColor"].AsArray<int>() is { Length: 3 } rgb) sparks.Color = ColorUtil.ToRgba(255, rgb[0], rgb[1], rgb[2]);
    }

    public override void OnGameTick(float deltaTime)
    {
        if ((wait -= deltaTime) > 0) return;
        wait = Every;
        sparks.MinPos.Set(entity.Pos.X - 0.2, entity.Pos.Y + 0.1, entity.Pos.Z - 0.2);
        sparks.AddPos.Set(0.4, 0.1, 0.4);
        entity.World.SpawnParticles(sparks);
    }

    public override string PropertyName() => "sylvaren.flame";
}
