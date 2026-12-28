using System.Collections.Generic;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

static class Land
{
    static readonly HashSet<string> natural =
    [
        "soil", "forestfloor", "bonysoil", "peat", "rawclay", "gravel", "dirtygravel", "muddygravel", "sludgygravel", "regolith", "sand", "sandwavy",
        "rock", "crackedrock", "ore", "crystal", "stalagsection", "meteorite", "termitemound", "lakeice", "glacierice", "packedglacierice",
        "packeddirt", "drypackeddirt", "stonepath", "stonepathfullblock", "stonepathslab", "stonepathstairs", "woodenpath",
        "crop", "deadcrop", "pumpkin", "pineapple", "sapling", "fruitingbush", "fruitingbushcutting", "bigberrybush", "smallberrybush", "fruittree",
        "bamboo", "ferntree", "saguarocactus", "wildbeehive", "carcass", "drycarcass", "bonyremains", "seashell",
        "aethornwood", "aethornleaves", "aethornheart", "aethornheartpart", "aethorncutting",
    ];

    public static Site SiteOf(Block block)
    {
        if (block.Id == 0) return Site.Free;
        string kind = block.FirstCodePart();
        if (block.IsLiquid() || natural.Contains(kind) || kind.StartsWith("log") && block.Variant["type"] is "grown" or "resin" or "resinharvested") return Site.Natural;
        if (block.EntityClass != null || block.Variant["type"] == "placed") return Site.Built;
        bool isWild = block.BlockMaterial == EnumBlockMaterial.Leaves || block.BlockMaterial is EnumBlockMaterial.Plant or EnumBlockMaterial.Snow && block.Replaceable >= 1000 || block.Replaceable >= 6000;
        return isWild ? Site.Free : Site.Built;
    }

    // the ground itself in the far cold, not what fell on it
    public static bool IsDeepSnow(Block block) => block.FirstCodePart() == "snowblock";

    public static bool IsWater(Block block) => block.IsLiquid() && block.BlockMaterial == EnumBlockMaterial.Water;

    // what a cut tree can still stand on
    public static bool Holds(Block block) => IsGround(block) || SiteOf(block) == Site.Built;

    static bool IsGround(Block block) => IsDeepSnow(block)
        || SiteOf(block) == Site.Natural && block.BlockMaterial is EnumBlockMaterial.Soil or EnumBlockMaterial.Sand or EnumBlockMaterial.Gravel or EnumBlockMaterial.Stone or EnumBlockMaterial.Ore or EnumBlockMaterial.Ice;

    // out of the hill, or down through the grass
    public static BlockPos Surface(IBlockAccessor blocks, BlockPos at)
    {
        var foot = at.Copy();
        while (IsGround(blocks.GetBlock(foot)) && foot.Y < blocks.MapSizeY - 1) foot.Up();
        while (SiteOf(blocks.GetBlock(foot.DownCopy())) == Site.Free && foot.Y > 1) foot.Down();
        return foot;
    }

    // under and around the foot of a tree, whatever grows there
    public static System.Func<int, int, int?> GroundUnder(IBlockAccessor blocks, BlockPos foot)
    {
        var at = foot.Copy();
        return (x, z) =>
        {
            for (int y = Footing.Highest - 1; y >= -Footing.Deepest; y--)
            {
                var block = blocks.GetBlock(at.Set(foot.X + x, foot.Y + y, foot.Z + z));
                if (block.Id == 0) continue;
                if (IsGround(block)) return y + 1;
                // it keeps to the foot beside a house
                if (SiteOf(block) == Site.Built) return 0;
            }
            return null;
        };
    }

    public static bool IsLoaded(IBlockAccessor blocks, BlockPos foot, int wide)
    {
        const int size = GlobalConstants.ChunkSize;
        for (int x = (foot.X - wide) / size; x <= (foot.X + wide) / size; x++)
            for (int z = (foot.Z - wide) / size; z <= (foot.Z + wide) / size; z++)
                if (blocks.GetChunk(x, foot.InternalY / size, z) == null) return false;
        return true;
    }
}
