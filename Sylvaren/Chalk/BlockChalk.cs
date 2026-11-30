using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public class BlockChalk : Block
{
    public static bool HeldBy(IPlayer? player) =>
        player?.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible.Code.Path == "chalkstick";

    // only with chalk in hand, or the marks would catch tools use
    public override Cuboidf[] GetSelectionBoxes(IBlockAccessor blockAccessor, BlockPos pos)
    {
        if (api is ICoreClientAPI capi && !HeldBy(capi.World.Player)) return [];
        return blockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.Boxes() ?? [];
    }

    public override void OnNeighbourBlockChange(IWorldAccessor world, BlockPos pos, BlockPos neibpos)
    {
        base.OnNeighbourBlockChange(world, pos, neibpos);
        if (world.Side == EnumAppSide.Server) world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.DropUnsupported();
    }
}
