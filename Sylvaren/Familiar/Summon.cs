using Sylvaren.Tree;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Familiar;

public static class Summon
{
    const string Key = "sylvaren:familiar";
    const string FormKey = "sylvaren:familiarform";
    const string DataKey = "sylvaren:familiardata";
    const string ColourKey = "sylvaren:familiarcolour";
    const string Guarded = "guardedPlayerUid";

    public static void Register(ICoreServerAPI api)
    {
        api.Event.PlayerDisconnect += player =>
        {
            if (Of(api, player.Entity) is { } familiar) SaveOnOwner(familiar, player.Entity);
        };
        api.Event.PlayerNowPlaying += player => Return(api, player);
        api.Event.OnEntityLoaded += entity => ReturnStray(api, entity);
        api.Event.OnEntityDespawn += (entity, despawn) =>
        {
            if (despawn?.Reason != EnumDespawnReason.Death || !IsFamiliar(entity) || Online(api, entity) is not { } owner) return;
            owner.Attributes.RemoveAttribute(FormKey);
            api.ModLoader.GetModSystem<Bonds>().Hold(owner.PlayerUID, 0);
        };
    }

    public static bool IsFamiliar(Entity entity) => entity.Code?.Domain == "sylvaren" && entity.Code.Path.StartsWith("familiar-");

    public static EntityProperties? TypeOf(IWorldAccessor world, string form) => world.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form));

    public static string? ColourOn(Entity wearer) => wearer.WatchedAttributes.GetString(ColourKey) is { Length: > 0 } colour ? colour : null;

    public static void Colour(Entity wearer, string? colour) => wearer.WatchedAttributes.SetString(ColourKey, colour ?? "");

    public static EntityPlayer? OwnerOf(Entity familiar) => familiar.World.PlayerByUid(familiar.WatchedAttributes.GetString(Guarded))?.Entity;

    public static Entity? Of(ICoreServerAPI api, Entity owner) => api.World.GetEntityById(owner.Attributes.GetLong(Key));

    public static void Call(ICoreServerAPI api, IPlayer caster, string form, Vec3d at, byte[]? data = null)
    {
        var owner = caster.Entity;
        if (Of(api, owner) is { } old) old.Die(EnumDespawnReason.Removed);
        if (TypeOf(api.World, form) is not { } type) return;
        var familiar = api.World.ClassRegistry.CreateEntity(type);
        if (data != null) familiar.FromBytes(new BinaryReader(new MemoryStream(data)), false);
        familiar.Pos.SetPos(at);
        familiar.PositionBeforeFalling.Set(at);
        familiar.WatchedAttributes.SetString(Guarded, caster.PlayerUID);
        if (ColourOn(familiar) == null) Colour(familiar, Bonds.BondOf(owner)?.Color);
        api.World.SpawnEntity(familiar);
        owner.Attributes.SetLong(Key, familiar.EntityId);
        owner.Attributes.SetString(FormKey, form);
        owner.WatchedAttributes.SetString(Perch.Key, "");
        owner.Attributes.RemoveAttribute(DataKey);
    }

    public static void Recall(ICoreServerAPI api, IPlayer caster, string form, Vec3d at) =>
        Call(api, caster, form, at, caster.Entity.Attributes.GetBytes(DataKey));

    // whole entity as the game saves it: health, fire, behaviours
    public static void SaveOnOwner(Entity familiar, Entity owner)
    {
        using var stream = new MemoryStream();
        familiar.ToBytes(new BinaryWriter(stream), false);
        owner.Attributes.SetBytes(DataKey, stream.ToArray());
        familiar.Die(EnumDespawnReason.Removed);
    }

    static void Return(ICoreServerAPI api, IServerPlayer player)
    {
        var entity = player.Entity;
        if (Perch.Form(entity) != null || Of(api, entity) is { Alive: true }) return;
        if (entity.Attributes.GetString(FormKey) is { Length: > 0 } form) Recall(api, player, form, entity.Pos.XYZ);
    }

    static void ReturnStray(ICoreServerAPI api, Entity entity)
    {
        if (!IsFamiliar(entity) || Online(api, entity)?.Attributes.GetLong(Key) == entity.EntityId) return;
        api.Event.RegisterCallback(_ => entity.Die(EnumDespawnReason.Removed), 0);
    }

    static EntityPlayer? Online(ICoreServerAPI api, Entity familiar) =>
        api.World.PlayerByUid(familiar.WatchedAttributes.GetString(Guarded)) is IServerPlayer { ConnectionState: EnumClientState.Playing } player ? player.Entity : null;
}
