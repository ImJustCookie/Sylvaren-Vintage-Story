using Sylvaren.Chalk;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public class BlockCircle : Block
{
    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        var hand = byPlayer.InventoryManager.ActiveHotbarSlot;
        var selection = byPlayer.CurrentBlockSelection ?? blockSel;
        if (ChalkStick.IsIn(hand) || BlockEntityCircle.At(world, selection.Position) is not { } circle || circle.PlaceAt(selection) is not int place
            || circle.Circle.FigureAt(place).IsEmpty)
            return base.OnBlockInteractStart(world, byPlayer, blockSel);
        if (world.Side == EnumAppSide.Server) circle.Offerings.LayOrTakeBack(byPlayer, hand, place);
        return true;
    }

    public override byte[] GetLightHsv(IBlockAccessor blockAccessor, BlockPos pos, ItemStack? stack = null) =>
        pos != null && blockAccessor.GetBlockEntity<BlockEntityCircle>(pos)?.Light.Hsv is { } light ? light : base.GetLightHsv(blockAccessor, pos, stack);

    public override void OnBlockRemoved(IWorldAccessor world, BlockPos pos)
    {
        world.BlockAccessor.GetBlockEntity<BlockEntityCircle>(pos)?.Light.TurnOff();
        base.OnBlockRemoved(world, pos);
    }

    public override void OnNeighbourBlockChange(IWorldAccessor world, BlockPos pos, BlockPos neibpos)
    {
        base.OnNeighbourBlockChange(world, pos, neibpos);
        if (world.Side != EnumAppSide.Server) return;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (BlockChalk.Wet(world, pos.AddCopy(dx, 0, dz)))
                {
                    world.BlockAccessor.BreakBlock(pos, null);
                    return;
                }
    }
}
