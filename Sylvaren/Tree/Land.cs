using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

static class Land
{
    public static bool IsLoaded(IBlockAccessor blocks, BlockPos foot, int wide)
    {
        const int size = GlobalConstants.ChunkSize;
        for (int x = (foot.X - wide) / size; x <= (foot.X + wide) / size; x++)
            for (int z = (foot.Z - wide) / size; z <= (foot.Z + wide) / size; z++)
                if (blocks.GetChunk(x, foot.InternalY / size, z) == null) return false;
        return true;
    }
}
