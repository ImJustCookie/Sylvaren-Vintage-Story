using Sylvaren.Chalk;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public class BlockCircle : Block
{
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
