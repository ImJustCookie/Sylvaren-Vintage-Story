using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Chalk;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Familiar;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class PutDown;

public static class Perch
{
    public const string Key = "sylvaren:perched";
    const double Reach = 3;

    public static string? Form(Entity player) => player.WatchedAttributes.GetString(Key) is { Length: > 0 } form ? form : null;

    public static void Up(EntityPlayer player, Entity familiar)
    {
        if (player.PlayerUID != familiar.WatchedAttributes.GetString("guardedPlayerUid") || player.Pos.DistanceTo(familiar.Pos) > Reach) return;
        player.WatchedAttributes.SetString(Key, familiar.Code.EndVariant());
        familiar.Die(EnumDespawnReason.Removed);
    }

    public static void Down(IServerPlayer player, PutDown _)
    {
        var entity = player.Entity;
        if (Form(entity) is not { } form || !entity.Controls.Sneak || !entity.RightHandItemSlot.Empty) return;
        Summon.Call((ICoreServerAPI)entity.Api, player, form, entity.Pos.XYZ);
    }

    // despawn and perch update land a moment apart
    public static void Linger(ICoreClientAPI capi, EntityPlayer player, byte[]? light)
    {
        player.LightHsv = light;
        capi.Event.RegisterCallback(_ =>
        {
            if (Form(player) == null) player.LightHsv = null;
        }, 1000);
    }

    public static byte[]? Light(ICoreAPI api, string? form) => Flame(api, form)?["lightHsv"].AsArray<byte>();

    public static JsonObject? Flame(ICoreAPI api, string? form) =>
        form == null ? null : api.World.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form))?.Client?.BehaviorsAsJsonObj
            ?.FirstOrDefault(b => b["code"].AsString() == "sylvaren.flame");
}

public class EntityBehaviorPerch(Entity entity) : EntityBehavior(entity)
{
    public override void OnInteract(EntityAgent byEntity, ItemSlot itemslot, Vec3d hitPosition, EnumInteractMode mode, ref EnumHandling handled)
    {
        if (mode != EnumInteractMode.Interact || byEntity is not EntityPlayer player) return;
        handled = EnumHandling.PreventDefault;
        Perch.Up(player, entity);
    }

    public override string PropertyName() => "sylvaren.perch";
}

public sealed class PerchClient : IRenderer
{
    readonly ICoreClientAPI capi;
    readonly Dictionary<string, (string Form, Shoulder Drawn)> perched = [];

    // after the bodies are drawn, before the familiar on them
    public double RenderOrder => 0.99;
    public int RenderRange => 99;

    public PerchClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.InWorldAction += Act;
        capi.Event.PlayerEntitySpawn += player => Watch(player.Entity);
        capi.Event.PlayerEntityDespawn += player => Drop(player.PlayerUID);
        capi.Event.LevelFinalize += () => Watch(capi.World.Player.Entity);
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-shoulder");
    }

    void Act(EnumEntityAction action, bool on, ref EnumHandling handled)
    {
        if (action != EnumEntityAction.InWorldRightMouseDown || !on) return;
        var me = capi.World.Player.Entity;
        if (Perch.Form(me) == null || !me.Controls.Sneak || !me.RightHandItemSlot.Empty) return;
        capi.Network.GetChannel(DrawChalk.Channel).SendPacket(new PutDown());
        handled = EnumHandling.PreventDefault;
    }

    void Watch(EntityPlayer player)
    {
        void Show()
        {
            var form = Perch.Form(player);
            bool had = perched.TryGetValue(player.PlayerUID, out var now);
            if (had && now.Form == form) return;
            if (form != null) player.LightHsv = Perch.Light(capi, form);
            else if (had) Perch.Linger(capi, player, Perch.Light(capi, now.Form));
            Drop(player.PlayerUID);
            if (form != null && Shoulder.Of(capi, player, form) is { } drawn) perched[player.PlayerUID] = (form, drawn);
        }
        player.WatchedAttributes.RegisterModifiedListener(Perch.Key, Show);
        Show();
    }

    void Drop(string uid)
    {
        if (!perched.Remove(uid, out var gone)) return;
        gone.Drawn.Dispose();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        foreach (var (_, drawn) in perched.Values) drawn.Place(deltaTime);
    }

    public void Dispose()
    {
        foreach (var uid in perched.Keys.ToList()) Drop(uid);
    }
}
