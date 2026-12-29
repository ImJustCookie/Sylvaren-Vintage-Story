using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace Sylvaren.Ritual;

public sealed class FocusClient
{
    const string HotKey = "sylvaren-focus";
    const double LoweredByPose = 5 / 16.0;

    // from our patch on the player's shape; arms weighted too or the idle pose drags the hands under the knees
    static readonly string[] weightedParts = ["LowerTorso", "UpperTorso", "UpperFootR", "UpperFootL", "LowerFootR", "LowerFootL",
        "UpperArmL", "LowerArmL", "UpperArmR", "LowerArmR", "Head"];
    static readonly AnimationMetaData pose = new AnimationMetaData
    {
        Code = "sylvaren-meditate",
        Animation = "sylvaren-meditate",
        BlendMode = EnumAnimationBlendMode.Average,
        EaseInSpeed = 0.6f,
        EaseOutSpeed = 6,
        ElementWeight = weightedParts.ToDictionary(bone => bone, _ => 80f),
        ElementBlendMode = weightedParts.ToDictionary(bone => bone, _ => EnumAnimationBlendMode.Average),
    }.Init();

    readonly ICoreClientAPI capi;
    readonly Dictionary<EntityPlayer, double> eyeHeightBeforePose = [];
    readonly SimpleParticleProperties motes = new(1, 2, ColorUtil.ToRgba(255, 0, 255, 255), new Vec3d(), new Vec3d(), new Vec3f(-0.05f, 0.05f, -0.05f), new Vec3f(0.05f, 0.2f, 0.05f), 1.2f, -0.02f, 0.2f, 0.4f);

    public FocusClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-focus"), GlKeys.R, HotkeyType.CharacterControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
        capi.Event.RegisterGameTickListener(_ => Show(), 100);
        capi.Event.OnEntityDespawn += (entity, _) =>
        {
            if (entity is EntityPlayer gone) eyeHeightBeforePose.Remove(gone);
        };
    }

    bool Toggle()
    {
        var me = capi.World.Player;
        var toggle = new FocusToggle { On = !me.Entity.WatchedAttributes.GetBool(Focus.Attribute) };
        if (toggle.On)
        {
            if (Tree.Bonds.BondOf(me.Entity) == null)
            {
                capi.TriggerIngameError(this, "focus", Lang.Get("sylvaren:focus-nobond"));
                return true;
            }
            if (Underfoot() is not { } circle)
            {
                capi.TriggerIngameError(this, "focus", Lang.Get("sylvaren:focus-nocircle"));
                return true;
            }
            (toggle.X, toggle.Y, toggle.Z) = (circle.Pos.X, circle.Pos.Y, circle.Pos.Z);
        }
        capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(toggle);
        return true;
    }

    BlockEntityCircle? Underfoot() =>
        BlockEntityCircle.At(capi.World, capi.World.Player.Entity.Pos.AsBlockPos) is { Circle.Spell: not null } circle && !Spell.WornOut(circle.Circle) ? circle : null;

    void Show()
    {
        foreach (var player in capi.World.AllOnlinePlayers)
        {
            if (player.Entity is not { } entity) continue;
            bool on = entity.WatchedAttributes.GetBool(Focus.Attribute);
            if (on && eyeHeightBeforePose.TryAdd(entity, entity.Properties.EyeHeight))
            {
                entity.Properties.EyeHeight -= LoweredByPose;
                entity.AnimManager.StartAnimation(pose);
            }
            else if (!on && eyeHeightBeforePose.Remove(entity, out double eyes))
            {
                entity.Properties.EyeHeight = eyes;
                entity.AnimManager.StopAnimation(pose.Code);
            }
            if (!on) continue;
            if (entity == capi.World.Player.Entity && (entity.Controls.TriesToMove || entity.Controls.Jump))
            {
                capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(new FocusToggle { On = false });
                continue;
            }
            motes.MinPos = entity.Pos.XYZ.Add(-0.4, 0, -0.4);
            motes.AddPos = new Vec3d(0.8, 0.1, 0.8);
            capi.World.SpawnParticles(motes);
        }
    }
}
