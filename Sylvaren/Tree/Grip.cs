using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;
using Vintagestory.GameContent;

namespace Sylvaren.Tree;

// who cuts their palm looks at the heart and stays there until the tree lets go
public class Grip : ModSystem, IRenderer
{
    const float TurnsBy = 7;

    ICoreClientAPI capi = null!;
    Vec3d? heart;
    float left;

    public double RenderOrder => 0;
    public int RenderRange => 0;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.RegisterRenderer(this, EnumRenderStage.Before, "sylvaren-grip");
        api.Input.InWorldAction += Refuse;
    }

    public void Take(Vec3d on, float seconds)
    {
        (heart, left) = (on, seconds);
        capi.World.Player.Entity.Controls.StopAllMovement();
        Bind(true);
    }

    public void LetGo()
    {
        if (heart == null) return;
        heart = null;
        Bind(false);
    }

    void Bind(bool isHeld)
    {
        ((ClientMain)capi.World).AllowCameraControl = !isHeld;
        // the arms follow the eyes only three quarters of the way
        if (capi.World.Player.Entity.Properties.Client.Renderer is EntityPlayerShapeRenderer arms) arms.HeldItemPitchFollowOverride = isHeld ? 1 : null;
    }

    void Refuse(EnumEntityAction action, bool on, ref EnumHandling handled)
    {
        if (heart != null && on && action is >= EnumEntityAction.Forward and <= EnumEntityAction.FloorSit or EnumEntityAction.Up or EnumEntityAction.Down) handled = EnumHandling.PreventDefault;
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (heart == null || capi.IsGamePaused) return;
        var player = capi.World.Player.Entity;
        left -= deltaTime;
        if (left <= 0 || !player.Alive)
        {
            LetGo();
            return;
        }
        double x = heart.X - player.Pos.X, y = heart.Y - player.Pos.Y - player.LocalEyePos.Y, z = heart.Z - player.Pos.Z;
        float turn = 1 - MathF.Exp(-TurnsBy * deltaTime), yaw = capi.Input.MouseYaw, pitch = capi.Input.MousePitch;
        yaw += GameMath.AngleRadDistance(yaw, (float)Math.Atan2(x, z)) * turn;
        pitch += (GameMath.PI - (float)Math.Atan2(y, Math.Sqrt(x * x + z * z)) - pitch) * turn;
        (capi.Input.MouseYaw, capi.Input.MousePitch) = (yaw, pitch);
        (player.Pos.Yaw, player.Pos.Pitch, player.BodyYaw) = (yaw, pitch, yaw);
    }

    public override void Dispose()
    {
        if (capi == null) return;
        capi.Input.InWorldAction -= Refuse;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Before);
    }
}
