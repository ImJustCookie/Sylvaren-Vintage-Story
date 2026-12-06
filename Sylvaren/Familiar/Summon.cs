using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Familiar;

public static class Summon
{
    const string Key = "sylvaren:familiar";

    public static Entity? Of(ICoreServerAPI api, Entity owner) => api.World.GetEntityById(owner.Attributes.GetLong(Key));

    public static void Call(ICoreServerAPI api, IPlayer caster, string form, Vec3d at)
    {
        var owner = caster.Entity;
        if (Of(api, owner) is { } old) old.Die(EnumDespawnReason.Removed);
        if (api.World.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form)) is not { } type) return;
        var familiar = api.World.ClassRegistry.CreateEntity(type);
        familiar.Pos.SetPos(at);
        familiar.WatchedAttributes.SetString("guardedPlayerUid", caster.PlayerUID);
        api.World.SpawnEntity(familiar);
        owner.Attributes.SetLong(Key, familiar.EntityId);
        owner.WatchedAttributes.SetString(Perch.Key, "");
    }
}
