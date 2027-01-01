using ProtoBuf;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Familiar;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class PerchToggle
{
    public long Familiar;
    public bool Aimed;
    public int X, Y, Z;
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
            Summon.Recall(api, player, form, Spot(api, entity, toggle) ?? entity.Pos.XYZ);
            return;
        }
        if (Summon.Of(api, entity) is not { Alive: true } familiar || familiar.EntityId != toggle.Familiar || entity.Pos.DistanceTo(familiar.Pos) > SylvarenConfig.ReachOf(api.World)) return;
        Summon.Colour(entity, Summon.ColourOn(familiar));
        entity.WatchedAttributes.SetString(Key, familiar.Code.EndVariant());
        Summon.SaveOnOwner(familiar, entity);
    }

    static Vec3d? Spot(ICoreServerAPI api, EntityPlayer player, PerchToggle toggle)
    {
        if (!toggle.Aimed) return null;
        var at = new Vec3d(toggle.X + 0.5, toggle.Y, toggle.Z + 0.5);
        bool clear = api.World.BlockAccessor.GetBlock(new BlockPos(toggle.X, toggle.Y, toggle.Z)).CollisionBoxes is not { Length: > 0 };
        return clear && player.Pos.DistanceTo(at) <= SylvarenConfig.ReachOf(api.World) ? at : null;
    }

    // despawn and perch update land a moment apart
    public static void KeepShownForAMoment(ICoreClientAPI capi, EntityPlayer player, byte[]? light)
    {
        player.LightHsv = light;
        capi.Event.RegisterCallback(_ =>
        {
            if (Form(player) == null) player.LightHsv = null;
        }, 1000);
    }
}
