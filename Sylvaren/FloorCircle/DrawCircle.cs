using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class DrawCircle(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent,
        ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (!firstEvent || blockSel?.Face != BlockFacing.UP || byEntity is not EntityPlayer { Player: { } player }) return;
        var world = byEntity.World;
        var centre = blockSel.Position.UpCopy();
        if (!world.BlockAccessor.GetBlock(blockSel.Position).SideSolid[BlockFacing.UP.Index]) return;

        handHandling = EnumHandHandling.PreventDefault;
        handling = EnumHandling.PreventSubsequent;
        if (player is not IServerPlayer serverPlayer) return;

        if (!OnFlatGround(world, centre))
        {
            serverPlayer.SendIngameError("uneven", Lang.GetL(serverPlayer.LanguageCode, "sylvaren:circle-uneven"));
            return;
        }
        if (world.GetBlock(new AssetLocation("sylvaren", "circle")) is not { } circle) return;
        string failure = "";
        var at = new BlockSelection { Position = centre, Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0, 0.5) };
        if (!circle.TryPlaceBlock(world, player, slot.Itemstack, at, ref failure))
            serverPlayer.SendIngameError(failure, Lang.GetL(serverPlayer.LanguageCode, "placefailure-" + failure));
    }

    static bool OnFlatGround(IWorldAccessor world, BlockPos centre)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (!world.BlockAccessor.GetBlock(centre.AddCopy(dx, -1, dz)).SideSolid[BlockFacing.UP.Index]) return false;
        return true;
    }
}
