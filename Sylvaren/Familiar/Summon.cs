using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Familiar;

public static class Summon
{
    const string Key = "sylvaren:familiar";
    const string FormKey = "sylvaren:familiarform";
    const string Guarded = "guardedPlayerUid";

    public static void Register(ICoreServerAPI api)
    {
        api.Event.PlayerDisconnect += player => Of(api, player.Entity)?.Die(EnumDespawnReason.Removed);
        api.Event.PlayerNowPlaying += player => Return(api, player);
        api.Event.OnEntityLoaded += entity => Stray(api, entity);
        api.Event.OnEntityDespawn += (entity, despawn) =>
        {
            if (despawn?.Reason == EnumDespawnReason.Death && IsFamiliar(entity) && Online(api, entity) is { } owner)
                owner.Attributes.RemoveAttribute(FormKey);
        };
    }

    public static bool IsFamiliar(Entity entity) => entity.Code?.Domain == "sylvaren" && entity.Code.Path.StartsWith("familiar-");

    public static EntityProperties? TypeOf(IWorldAccessor world, string form) => world.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form));

    public static EntityPlayer? OwnerOf(Entity familiar) => familiar.World.PlayerByUid(familiar.WatchedAttributes.GetString(Guarded))?.Entity;

    public static Entity? Of(ICoreServerAPI api, Entity owner) => api.World.GetEntityById(owner.Attributes.GetLong(Key));

    public static void Call(ICoreServerAPI api, IPlayer caster, string form, Vec3d at)
    {
        var owner = caster.Entity;
        if (Of(api, owner) is { } old) old.Die(EnumDespawnReason.Removed);
        if (TypeOf(api.World, form) is not { } type) return;
        var familiar = api.World.ClassRegistry.CreateEntity(type);
        familiar.Pos.SetPos(at);
        familiar.WatchedAttributes.SetString(Guarded, caster.PlayerUID);
        api.World.SpawnEntity(familiar);
        owner.Attributes.SetLong(Key, familiar.EntityId);
        owner.Attributes.SetString(FormKey, form);
        owner.WatchedAttributes.SetString(Perch.Key, "");
    }

    static void Return(ICoreServerAPI api, IServerPlayer player)
    {
        var entity = player.Entity;
        if (Perch.Form(entity) != null || Of(api, entity) is { Alive: true }) return;
        if (entity.Attributes.GetString(FormKey) is { Length: > 0 } form) Call(api, player, form, entity.Pos.XYZ);
    }

    // one saved before its caster left, loaded back with the chunk
    static void Stray(ICoreServerAPI api, Entity entity)
    {
        if (!IsFamiliar(entity) || Online(api, entity)?.Attributes.GetLong(Key) == entity.EntityId) return;
        api.Event.RegisterCallback(_ => entity.Die(EnumDespawnReason.Removed), 0);
    }

    static EntityPlayer? Online(ICoreServerAPI api, Entity familiar) =>
        api.World.PlayerByUid(familiar.WatchedAttributes.GetString(Guarded)) is IServerPlayer { ConnectionState: EnumClientState.Playing } player ? player.Entity : null;
}
