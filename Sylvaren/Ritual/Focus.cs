using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Core.Spells;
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
    const double Drift = 0.15, Tick = 0.1;

    readonly ICoreServerAPI api;
    readonly Dictionary<string, (BlockPos Circle, Vec3d Start, float Health)> focusing = [];

    public Focus(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.RegisterGameTickListener(_ => Step(), (int)(Tick * 1000));
        api.Event.PlayerDisconnect += player => Stop(player, null);
        api.Event.PlayerNowPlaying += player => Stop(player, null);
    }

    public BlockPos? CircleOf(string uid) => focusing.TryGetValue(uid, out var state) ? state.Circle : null;

    public void Toggle(IServerPlayer player, FocusToggle toggle)
    {
        if (!toggle.On)
        {
            Stop(player, null);
            return;
        }
        if (Tree.Bonds.Of(player.Entity) == null) return;
        var pos = new BlockPos(toggle.X, toggle.Y, toggle.Z);
        if (api.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(pos) is not { Circle.Spell: not null } target || Spell.WornOut(target.Circle)) return;
        if (!target.Under(player.Entity)) return;
        if (focusing.ContainsKey(player.PlayerUID)) return;
        focusing[player.PlayerUID] = (pos, player.Entity.Pos.XYZ, Health(player));
        player.Entity.WatchedAttributes.SetBool(Attribute, true);
    }

    void Step()
    {
        foreach (var (uid, state) in focusing.ToList())
        {
            if (api.World.PlayerByUid(uid) is not IServerPlayer player) { focusing.Remove(uid); continue; }
            bool moved = player.Entity.Pos.XYZ.DistanceTo(state.Start) > Drift;
            bool hurt = Health(player) < state.Health;
            if (api.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(state.Circle) is not { Circle.Spell: not null } circle || Spell.WornOut(circle.Circle) || moved || hurt)
                Stop(player, "sylvaren:focus-broken");
        }
    }

    void Stop(IServerPlayer player, string? why)
    {
        bool was = focusing.Remove(player.PlayerUID);
        // saved with the player, so a game left mid focus comes back still focusing unless cleared
        if (player.Entity?.WatchedAttributes is { } watched && watched.GetBool(Attribute)) watched.SetBool(Attribute, false);
        if (!was) return;
        if (why != null) player.SendIngameError("focus", Lang.GetL(player.LanguageCode, why));
    }

    static float Health(IServerPlayer player) => player.Entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0;
}
