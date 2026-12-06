using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Familiar;

// listed after taskai so it slows what the AI just asked for
public class EntityBehaviorPaddle(Entity entity) : EntityBehavior(entity)
{
    float speed = 1;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        speed = attributes["swimSpeed"].AsFloat(1);
    }

    public override void OnGameTick(float deltaTime)
    {
        if (!entity.Swimming || entity is not EntityAgent agent) return;
        var c = agent.Controls;
        c.WalkVector.X *= speed;
        c.WalkVector.Z *= speed;
        c.FlyVector.X *= speed;
        c.FlyVector.Z *= speed;
    }

    public override string PropertyName() => "sylvaren.paddle";
}
