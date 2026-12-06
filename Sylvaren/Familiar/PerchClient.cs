using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace Sylvaren.Familiar;

public sealed class PerchClient : IRenderer
{
    const string HotKey = "sylvaren-perch";
    // vanilla player animations, both loop so they are stopped after one pass
    const string PickUp = "petsmall", PutDown = "placeblock";
    const int PickUpMs = 1000, PutDownMs = 600;

    readonly ICoreClientAPI capi;
    readonly Dictionary<string, (string Form, EntityPlayer Carrier, Shoulder Drawn)> perched = [];

    // after the bodies are drawn, before the familiar on them
    public double RenderOrder => 0.99;
    public int RenderRange => 99;

    public PerchClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-perch"), GlKeys.K, HotkeyType.CharacterControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
        capi.Event.PlayerEntitySpawn += player => Watch(player.Entity);
        // the client can swap a player's entity for a new one, the shoulder goes with the one it sits on
        capi.Event.PlayerEntityDespawn += player =>
        {
            if (perched.TryGetValue(player.PlayerUID, out var now) && now.Carrier == player.Entity) Drop(player.PlayerUID);
        };
        capi.Event.LevelFinalize += () => Watch(capi.World.Player.Entity);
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

    void Watch(EntityPlayer player)
    {
        void Show(bool moved)
        {
            var form = Perch.Form(player);
            bool had = perched.TryGetValue(player.PlayerUID, out var now);
            if (had && now.Form == form && now.Carrier == player) return;
            if (moved && form != null && now.Form == null) Gesture(player, PickUp, PickUpMs);
            if (moved && form == null && now.Form != null) Gesture(player, PutDown, PutDownMs);
            Drop(player.PlayerUID);
            if (form == null && now.Form != null) Perch.Linger(capi, player, Flame.Of(capi, now.Form)?.Light);
            if (form != null && Shoulder.Of(capi, player, form) is { } drawn) perched[player.PlayerUID] = (form, player, drawn);
        }
        player.WatchedAttributes.RegisterModifiedListener(Perch.Key, () => Show(true));
        Show(false);
    }

    void Gesture(EntityPlayer player, string code, int ms)
    {
        player.AnimManager.StartAnimation(code);
        capi.Event.RegisterCallback(_ => player.AnimManager?.StopAnimation(code), ms);
    }

    void Drop(string uid)
    {
        if (!perched.Remove(uid, out var gone)) return;
        gone.Drawn.Dispose();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        foreach (var (_, _, drawn) in perched.Values) drawn.Place(deltaTime);
    }

    public void Dispose()
    {
        foreach (var uid in perched.Keys.ToList()) Drop(uid);
    }
}
