using System;
using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Ritual;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class FocusToggle
{
    public bool On;
    public int X, Y, Z;
}

public sealed class Focus
{
    public const string Attribute = "sylvaren:focus", Progress = "sylvaren:focusprogress", Target = "sylvaren:focuscircle";
    const double Drift = 0.15, Sight = 35 * Math.PI / 180, Tick = 0.1;
    const float Seconds = 6;

    readonly ICoreServerAPI api;
    readonly SylvarenModSystem mod;
    readonly Dictionary<string, (BlockPos Circle, Vec3d Start, float Health, float Done)> focusing = [];

    public Focus(ICoreServerAPI api, SylvarenModSystem mod)
    {
        this.api = api;
        this.mod = mod;
        api.Event.RegisterGameTickListener(_ => Step(), (int)(Tick * 1000));
        api.Event.PlayerDisconnect += player => Stop(player, null);
    }

    // On while focusing: another circle was looked at, it starts over
    public void Toggle(IServerPlayer player, FocusToggle toggle)
    {
        if (!toggle.On)
        {
            Stop(player, null);
            return;
        }
        var pos = new BlockPos(toggle.X, toggle.Y, toggle.Z);
        if (api.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(pos) is not { Circle.Spell: not null } target || Spell.WornOut(target.Circle)) return;
        if (player.Entity.Pos.DistanceTo(pos.ToVec3d().Add(0.5, 0, 0.5)) > EditCircle.Reach) return;
        bool already = focusing.TryGetValue(player.PlayerUID, out var state);
        if (already && state.Circle == pos) return;
        focusing[player.PlayerUID] = already ? state with { Circle = pos, Done = 0 } : (pos, player.Entity.Pos.XYZ, Health(player), 0);
        var watched = player.Entity.WatchedAttributes;
        watched.SetInt(Target + "x", pos.X);
        watched.SetInt(Target + "y", pos.Y);
        watched.SetInt(Target + "z", pos.Z);
        watched.SetFloat(Progress, 0);
        watched.SetBool(Attribute, true);
    }

    void Step()
    {
        foreach (var (uid, state) in focusing.ToList())
        {
            if (api.World.PlayerByUid(uid) is not IServerPlayer player) { focusing.Remove(uid); continue; }
            bool moved = player.Entity.Pos.XYZ.DistanceTo(state.Start) > Drift;
            bool hurt = Health(player) < state.Health;
            if (api.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(state.Circle) is not { Circle.Spell: not null } circle || Spell.WornOut(circle.Circle) || moved || hurt)
            {
                Stop(player, "sylvaren:focus-broken");
                continue;
            }
            if (!Looks(player, state.Circle)) continue;
            float done = state.Done + (float)Tick / Seconds;
            focusing[uid] = state with { Done = done };
            player.Entity.WatchedAttributes.SetFloat(Progress, done);
            if (done >= 1) Complete(player, circle);
        }
    }

    void Complete(IServerPlayer player, BlockEntityCircle circle)
    {
        Stop(player, null);
        if (mod.Script is not { } script) return;
        var casting = Casting.Read(circle.Circle, script, circle.Offered);
        if (casting.Failure is { } hint)
        {
            player.SendMessage(GlobalConstants.CurrentChatGroup, Lang.GetL(player.LanguageCode, "sylvaren:hint-" + hint.ToString().ToLowerInvariant()), EnumChatType.Notification);
            return;
        }
        circle.Burn(casting.Burnt);
        Book.SpellBook.Solve(player, casting.Spell!, casting.Variant!, script);
        if (circle.Circle.Trigger == Trigger.Now)
        {
            Release.Cast(api, circle, player);
            return;
        }
        circle.Circle.Arm();
        circle.MarkDirty(true);
    }

    static bool Looks(IServerPlayer player, BlockPos circle)
    {
        var entity = player.Entity;
        var eye = entity.Pos.XYZ.Add(0, entity.LocalEyePos.Y, 0);
        var to = circle.ToVec3d().Add(0.5, 0, 0.5).Sub(eye).Normalize();
        var view = entity.Pos.GetViewVector();
        double dot = to.X * view.X + to.Y * view.Y + to.Z * view.Z;
        return Math.Acos(Math.Clamp(dot, -1, 1)) < Sight;
    }

    void Stop(IServerPlayer player, string? why)
    {
        if (!focusing.Remove(player.PlayerUID)) return;
        player.Entity.WatchedAttributes.SetBool(Attribute, false);
        if (why != null) player.SendIngameError("focus", Lang.GetL(player.LanguageCode, why));
    }

    static float Health(IServerPlayer player) => player.Entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0;
}
