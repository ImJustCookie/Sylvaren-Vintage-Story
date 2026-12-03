using System.Collections.Generic;
using Sylvaren.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace Sylvaren.Ritual;

public sealed class FocusClient
{
    const string HotKey = "sylvaren-focus", Pose = "sitflooridle";

    readonly ICoreClientAPI capi;
    readonly HashSet<long> seated = [];
    readonly SimpleParticleProperties spark = new(2, 3, ColorUtil.ToRgba(255, 0, 255, 255), new Vec3d(), new Vec3d(), new Vec3f(-0.02f, 0.02f, -0.02f), new Vec3f(0.02f, 0.08f, 0.02f), 0.6f, 0, 0.15f, 0.3f);
    readonly SimpleParticleProperties motes = new(1, 2, ColorUtil.ToRgba(255, 0, 255, 255), new Vec3d(), new Vec3d(), new Vec3f(-0.05f, 0.05f, -0.05f), new Vec3f(0.05f, 0.2f, 0.05f), 1.2f, -0.02f, 0.2f, 0.4f);

    public FocusClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-focus"), GlKeys.G, HotkeyType.CharacterControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
        capi.Event.RegisterGameTickListener(_ => Show(), 100);
    }

    bool Toggle()
    {
        var me = capi.World.Player;
        var toggle = new FocusToggle { On = !me.Entity.WatchedAttributes.GetBool(Focus.Attribute) };
        if (toggle.On)
        {
            if (Looked() is not { } circle)
            {
                capi.TriggerIngameError(this, "focus", Lang.Get("sylvaren:focus-nocircle"));
                return true;
            }
            (toggle.X, toggle.Y, toggle.Z) = (circle.Pos.X, circle.Pos.Y, circle.Pos.Z);
        }
        capi.Network.GetChannel(DrawChalk.Channel).SendPacket(toggle);
        return true;
    }

    BlockEntityCircle? Looked() =>
        capi.World.Player.CurrentBlockSelection is { } looked && BlockEntityCircle.At(capi.World, looked.Position) is { Circle.Spell: not null } circle && !Spell.WornOut(circle.Circle) ? circle : null;

    void Show()
    {
        foreach (var player in capi.World.AllOnlinePlayers)
        {
            if (player.Entity is not { } entity) continue;
            bool on = entity.WatchedAttributes.GetBool(Focus.Attribute);
            if (on && seated.Add(entity.EntityId)) entity.AnimManager.StartAnimation(Pose);
            else if (!on && seated.Remove(entity.EntityId)) entity.AnimManager.StopAnimation(Pose);
            if (!on) continue;
            motes.MinPos = entity.Pos.XYZ.Add(-0.4, 0, -0.4);
            motes.AddPos = new Vec3d(0.8, 0.1, 0.8);
            capi.World.SpawnParticles(motes);
            var w = entity.WatchedAttributes;
            var at = new BlockPos(w.GetInt(Focus.Target + "x"), w.GetInt(Focus.Target + "y"), w.GetInt(Focus.Target + "z"));
            if (entity == capi.World.Player.Entity && Looked() is { } looked && looked.Pos != at)
                capi.Network.GetChannel(DrawChalk.Channel).SendPacket(new FocusToggle { On = true, X = looked.Pos.X, Y = looked.Pos.Y, Z = looked.Pos.Z });
            if (capi.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(at) is { } circle)
                Energy(circle, entity.WatchedAttributes.GetFloat(Focus.Progress));
        }
    }

    void Energy(BlockEntityCircle circle, float done)
    {
        var flow = Flow.From(circle.Circle);
        float reached = done * (Flow.Deepest(flow) + 1);
        var origin = circle.Pos.ToVec3d().Add(-1, 0.05, -1);
        foreach (var ((a, b), depth) in flow)
        {
            if (depth >= reached) break;
            var (ax, az) = Layout.PlaceCentre(a);
            var (bx, bz) = Layout.PlaceCentre(b);
            double t = capi.World.Rand.NextDouble();
            spark.MinPos = origin.AddCopy((ax + (bx - ax) * t) / 16, 0, (az + (bz - az) * t) / 16);
            capi.World.SpawnParticles(spark);
        }
    }
}
