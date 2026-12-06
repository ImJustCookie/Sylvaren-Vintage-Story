using System.Linq;
using ProtoBuf;
using Sylvaren.Chalk;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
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

    public static byte[]? Light(ICoreAPI api, string? form) =>
        form == null ? null : api.World.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form))?.Client?.BehaviorsAsJsonObj
            ?.FirstOrDefault(b => b["code"].AsString() == "sylvaren.flame")?["lightHsv"].AsArray<byte>();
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

public sealed class PerchClient
{
    readonly ICoreClientAPI capi;

    public PerchClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.InWorldAction += Act;
        capi.Event.PlayerEntitySpawn += player => Watch(player.Entity);
        capi.Event.LevelFinalize += () => Watch(capi.World.Player.Entity);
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
        void Shine() => player.LightHsv = Perch.Light(capi, Perch.Form(player));
        player.WatchedAttributes.RegisterModifiedListener(Perch.Key, Shine);
        Shine();
    }
}
