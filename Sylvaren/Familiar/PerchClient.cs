using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace Sylvaren.Familiar;

public sealed class PerchClient : IRenderer
{
    const string HotKey = "sylvaren-perch";
    // vanilla, loops, so it is stopped after one pass
    const string Gesture = "twohandplaceblock";
    const int GestureMs = 450;
    const int SyncMs = 50;

    readonly ICoreClientAPI capi;
    readonly long syncer;
    readonly Dictionary<string, (string? Form, EntityPlayer Carrier, Shoulder? Drawn)> seen = [];
    readonly List<string> gone = [];

    // after the bodies are drawn, before the familiar on them
    public double RenderOrder => 0.99;
    public int RenderRange => 99;

    public PerchClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-perch"), GlKeys.K, HotkeyType.CharacterControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
        syncer = capi.Event.RegisterGameTickListener(_ => FollowPerchChanges(), SyncMs);
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-shoulder");
    }

    bool Toggle()
    {
        var me = capi.World.Player;
        long looked = me.CurrentEntitySelection?.Entity is { } entity && entity.WatchedAttributes.GetString("guardedPlayerUid") == me.PlayerUID ? entity.EntityId : 0;
        if (Perch.Form(me.Entity) == null && looked == 0) return false;
        var toggle = new PerchToggle { Familiar = looked };
        if (me.CurrentBlockSelection is { } aim)
        {
            var spot = aim.Position.AddCopy(aim.Face);
            (toggle.Aimed, toggle.X, toggle.Y, toggle.Z) = (true, spot.X, spot.Y, spot.Z);
        }
        capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(toggle);
        return true;
    }

    void FollowPerchChanges()
    {
        foreach (var player in capi.World.AllOnlinePlayers)
            if (player.Entity is { } entity) FollowPerchChanges(entity);
        foreach (var (uid, now) in seen)
            if (capi.World.PlayerByUid(uid)?.Entity != now.Carrier) gone.Add(uid);
        foreach (var uid in gone) Drop(uid);
        gone.Clear();
    }

    // same body with a new form: the key was pressed; a new body: the client reloaded the player
    void FollowPerchChanges(EntityPlayer player)
    {
        var form = Perch.Form(player);
        seen.TryGetValue(player.PlayerUID, out var now);
        if (now.Carrier == player && now.Form == form) return;
        if (now.Carrier == player)
        {
            Swing(player);
            if (form == null && now.Form != null) Perch.KeepShownForAMoment(capi, player, Spirit.Of(player, now.Form)?.Light);
        }
        now.Drawn?.Dispose();
        seen[player.PlayerUID] = (form, player, form == null ? null : Shoulder.Of(capi, player, form));
    }

    void Swing(EntityPlayer player)
    {
        player.AnimManager.StartAnimation(Gesture);
        capi.Event.RegisterCallback(_ => player.AnimManager?.StopAnimation(Gesture), GestureMs);
    }

    void Drop(string uid)
    {
        if (seen.Remove(uid, out var now)) now.Drawn?.Dispose();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        foreach (var (_, _, drawn) in seen.Values) drawn?.Place(deltaTime);
    }

    public void Dispose()
    {
        capi.Event.UnregisterGameTickListener(syncer);
        foreach (var (_, _, drawn) in seen.Values) drawn?.Dispose();
        seen.Clear();
    }
}
