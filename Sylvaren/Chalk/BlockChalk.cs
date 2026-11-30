using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public class BlockChalk : Block
{
    public override void OnNeighbourBlockChange(IWorldAccessor world, BlockPos pos, BlockPos neibpos)
    {
        base.OnNeighbourBlockChange(world, pos, neibpos);
        if (world.Side == EnumAppSide.Server) world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos)?.DropUnsupported();
    }
}
