using Sylvaren.Core.Spells;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

// listed after taskai so it sees and scales what the AI just asked for
public class EntityBehaviorPaddle(Entity entity) : EntityBehavior(entity)
{
    const float Settle = 0.3f, Resync = 5;
    const double Stirring = 0.003;
    const float Turn = 6;

    float speed = 1, still;
    float follow, near;
    string? playing;

    public override void Initialize(EntityProperties properties, JsonObject attributes)
    {
        base.Initialize(properties, attributes);
        speed = attributes["swimSpeed"].AsFloat(1);
        follow = attributes["swimFollow"].AsFloat(0);
        near = attributes["swimNear"].AsFloat(1.5f);
    }

    public override void OnGameTick(float deltaTime)
    {
        if (!entity.Alive || entity is not EntityAgent agent) return;
        var c = agent.Controls;
        if (entity.Swimming && follow > 0 && Summon.OwnerOf(entity) is { } owner) FollowUnderWater(c, owner, deltaTime);
        else if (entity.Swimming)
        {
            c.WalkVector.X *= speed;
            c.WalkVector.Z *= speed;
            c.FlyVector.X *= speed;
            c.FlyVector.Z *= speed;
        }
        var m = entity.Pos.Motion;
        bool moving = m.LengthSq() > Stirring * Stirring;
        still = moving ? 0 : still + deltaTime;
        Play(Gait(entity.Swimming, still < Settle));
        // a client still logging in misses the stop and walks on the spot until resent
        if (still > Resync)
        {
            still = Settle;
            entity.AnimManager.AnimationsDirty = true;
        }
    }

    // vanilla only paths on the surface and circles its caster
    void FollowUnderWater(EntityControls c, Entity owner, float dt)
    {
        var to = owner.Pos.XYZ.Add(owner.LocalEyePos).Sub(entity.Pos.XYZ);
        var (x, y, z) = Swim.StepToward(to.X, to.Y, to.Z, near, follow);
        c.WalkVector.Set(x, 0, z);
        c.FlyVector.Set(x, y, z);
        var m = entity.Pos.Motion;
        if (x == 0 && z == 0) m.Set(m.X * 0.8, m.Y, m.Z * 0.8);
        else entity.Pos.Yaw += GameMath.Clamp(GameMath.AngleRadDistance(entity.Pos.Yaw, (float)Math.Atan2(x, z)), -Turn * dt, Turn * dt);
        if (y == 0) m.Y = 0;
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
