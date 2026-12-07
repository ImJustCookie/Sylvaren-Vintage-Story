using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Familiar;

// listed after taskai so it sees and scales what the AI just asked for
public class EntityBehaviorPaddle(Entity entity) : EntityBehavior(entity)
{
    const float Settle = 0.3f;

    float speed = 1, still;
    string? playing;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        speed = attributes["swimSpeed"].AsFloat(1);
    }

    public override void OnGameTick(float deltaTime)
    {
        if (!entity.Alive || entity is not EntityAgent agent) return;
        var c = agent.Controls;
        bool moving = c.WalkVector.X != 0 || c.WalkVector.Z != 0 || c.FlyVector.X != 0 || c.FlyVector.Z != 0;
        if (entity.Swimming)
        {
            c.WalkVector.X *= speed;
            c.WalkVector.Z *= speed;
            c.FlyVector.X *= speed;
            c.FlyVector.Z *= speed;
        }
        still = moving ? 0 : still + deltaTime;
        Play(Gait(entity.Swimming, still < Settle));
    }

    string? Gait(bool wet, bool moving)
    {
        string swim = moving ? "swim" : "idle_swim";
        return wet && entity.Properties.Client.AnimationsByMetaCode.ContainsKey(swim) ? swim : moving ? "walk" : null;
    }

    void Play(string? code)
    {
        if (code == playing) return;
        if (playing != null) entity.AnimManager.StopAnimation(playing);
        if (code != null) entity.AnimManager.StartAnimation(code);
        playing = code;
    }

    public override string PropertyName() => "sylvaren.paddle";
}
