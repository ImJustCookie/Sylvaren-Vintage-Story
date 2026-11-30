using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public class BlockChalk : Block
{
    public static bool Wet(IWorldAccessor world, BlockPos pos) => world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid).IsLiquid();

    public override void OnNeighbourBlockChange(IWorldAccessor world, BlockPos pos, BlockPos neibpos)
    {
        base.OnNeighbourBlockChange(world, pos, neibpos);
        if (world.Side != EnumAppSide.Server) return;
        if (Wet(world, pos)) world.BlockAccessor.SetBlock(0, pos);
        else world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.DropUnsupported();
    }
}
