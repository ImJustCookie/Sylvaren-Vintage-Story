using ProtoBuf;
using Sylvaren.Tree;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Meditation;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class FocusToggle
{
    public bool On;
}

public sealed class Focus
{
    public const string Attribute = "sylvaren:focus";
    const double Drift = 0.15;
    const int Every = 100, Second = 1000;

    readonly ICoreServerAPI api;
    readonly Dictionary<string, (Vec3d Start, float Health, long PaidUntil)> focusing = [];

    public Focus(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.RegisterGameTickListener(_ => Step(), Every);
        api.Event.PlayerDisconnect += player => Stop(player, null);
        api.Event.PlayerNowPlaying += player => Stop(player, null);
    }

    public BlockPos? PlaceOf(string uid) => focusing.TryGetValue(uid, out var state) ? state.Start.AsBlockPos : null;

    public void Toggle(IServerPlayer player, FocusToggle toggle)
    {
        if (!toggle.On)
        {
            Stop(player, null);
            return;
        }
        if (Bonds.BondOf(player.Entity) == null || !player.Entity.Alive || player.Entity.MountedOn != null || focusing.ContainsKey(player.PlayerUID)) return;
        if (!Bond.MayMeditateForASecond(player))
        {
            Tell(player, "sylvaren:focus-empty");
            return;
        }
        focusing[player.PlayerUID] = (player.Entity.Pos.XYZ, Health(player), api.World.ElapsedMilliseconds + Second);
        player.Entity.WatchedAttributes.SetBool(Attribute, true);
    }

    void Step()
    {
        foreach (var (uid, state) in focusing.ToList())
        {
            if (api.World.PlayerByUid(uid) is not IServerPlayer player) { focusing.Remove(uid); continue; }
            bool moved = player.Entity.Pos.XYZ.DistanceTo(state.Start) > Drift;
            bool hurt = Health(player) < state.Health;
            if (moved || hurt || Bonds.BondOf(player.Entity) == null) Stop(player, "sylvaren:focus-broken");
            else if (api.World.ElapsedMilliseconds < state.PaidUntil) continue;
            else if (Bond.MayMeditateForASecond(player)) focusing[uid] = state with { PaidUntil = state.PaidUntil + Second };
            else Stop(player, "sylvaren:focus-empty");
        }
    }

    Bonds Bond => api.ModLoader.GetModSystem<Bonds>();

    void Stop(IServerPlayer player, string? why)
    {
        bool was = focusing.Remove(player.PlayerUID);
        // saved with the player, so a game left mid focus comes back still focusing unless cleared
        if (player.Entity?.WatchedAttributes is { } watched && watched.GetBool(Attribute)) watched.SetBool(Attribute, false);
        if (was && why != null) Tell(player, why);
    }

    static void Tell(IServerPlayer player, string key) => player.SendIngameError("focus", Lang.GetL(player.LanguageCode, key));

    static float Health(IServerPlayer player) => player.Entity.WatchedAttributes.GetTreeAttribute("health")?.GetFloat("currenthealth") ?? 0;
}
