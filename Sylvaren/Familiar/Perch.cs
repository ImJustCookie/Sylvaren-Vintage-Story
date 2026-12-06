using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Server;

namespace Sylvaren.Familiar;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class PerchToggle
{
    public long Familiar;
}

public static class Perch
{
    public const string Key = "sylvaren:perched";

    public static string? Form(Entity player) => player.WatchedAttributes.GetString(Key) is { Length: > 0 } form ? form : null;

    public static void Toggle(IServerPlayer player, PerchToggle toggle)
    {
        var entity = player.Entity;
        var api = (ICoreServerAPI)entity.Api;
        if (Form(entity) is { } form)
        {
            Summon.Call(api, player, form, entity.Pos.XYZ);
            return;
        }
        if (Summon.Of(api, entity) is not { Alive: true } familiar || familiar.EntityId != toggle.Familiar || entity.Pos.DistanceTo(familiar.Pos) > SylvarenConfig.ReachOf(api.World)) return;
        entity.WatchedAttributes.SetString(Key, familiar.Code.EndVariant());
        familiar.Die(EnumDespawnReason.Removed);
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
}
