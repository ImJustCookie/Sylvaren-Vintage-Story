using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.FloorCircle;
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
    public const string Attribute = "sylvaren:focus";
    const double Drift = 0.15;

    readonly ICoreServerAPI api;
    readonly Dictionary<string, (BlockPos Circle, Vec3d Start, float Health)> focusing = [];

    public Focus(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.RegisterGameTickListener(_ => Tick(), 100);
        api.Event.PlayerDisconnect += player => Stop(player, null);
    }

    public void Toggle(IServerPlayer player, FocusToggle toggle)
    {
        if (!toggle.On || focusing.ContainsKey(player.PlayerUID))
        {
            Stop(player, null);
            return;
        }
        var pos = new BlockPos(toggle.X, toggle.Y, toggle.Z);
        if (api.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(pos) is not { Circle.Spell: not null }) return;
        if (player.Entity.Pos.DistanceTo(pos.ToVec3d().Add(0.5, 0, 0.5)) > EditCircle.Reach) return;
        focusing[player.PlayerUID] = (pos, player.Entity.Pos.XYZ, Health(player));
        player.Entity.WatchedAttributes.SetBool(Attribute, true);
    }

    void Tick()
    {
        foreach (var (uid, state) in focusing.ToList())
        {
            if (api.World.PlayerByUid(uid) is not IServerPlayer player) { focusing.Remove(uid); continue; }
            bool moved = player.Entity.Pos.XYZ.DistanceTo(state.Start) > Drift;
            bool hurt = Health(player) < state.Health;
            bool gone = api.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(state.Circle) is not { Circle.Spell: not null };
            if (moved || hurt || gone) Stop(player, "sylvaren:focus-broken");
        }
    }

    void Stop(IServerPlayer player, string? why)
    {
        if (!focusing.Remove(player.PlayerUID)) return;
        player.Entity.WatchedAttributes.SetBool(Attribute, false);
        if (why != null) player.SendIngameError("focus", Lang.GetL(player.LanguageCode, why));
    }

    static float Health(IServerPlayer player) => player.Entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0;
}
