using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public class BlockChalk : Block
{
    public static bool Wet(IWorldAccessor world, BlockPos pos) => world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid).IsLiquid();

    public override byte[] GetLightHsv(IBlockAccessor blockAccessor, BlockPos pos, ItemStack? stack = null) =>
        pos != null && blockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.Light.Hsv is { } light ? light : base.GetLightHsv(blockAccessor, pos, stack);

    public override void OnBlockRemoved(IWorldAccessor world, BlockPos pos)
    {
        world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.Light.TurnOff();
        base.OnBlockRemoved(world, pos);
    }

    public override void OnNeighbourBlockChange(IWorldAccessor world, BlockPos pos, BlockPos neibpos)
    {
        base.OnNeighbourBlockChange(world, pos, neibpos);
        if (world.Side != EnumAppSide.Server) return;
        if (Wet(world, pos)) world.BlockAccessor.SetBlock(0, pos);
        else world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.DropUnsupported();
    }
}
