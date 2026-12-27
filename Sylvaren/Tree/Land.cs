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
        "aethornwood", "aethornleaves", "aethornheart", "aethornheartpart",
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

    // to be read away from the main thread
    public static System.Func<(int X, int Y, int Z), Site> Around(IWorldAccessor world, BlockPos foot)
    {
        var blocks = world.GetBlockAccessor(false, false, false);
        var known = new Dictionary<int, Site>();
        var at = foot.Copy();
        return cell =>
        {
            var block = blocks.GetBlock(at.Set(foot.X + cell.X, foot.Y + cell.Y, foot.Z + cell.Z));
            if (!known.TryGetValue(block.Id, out var site)) known[block.Id] = site = SiteOf(block);
            return site;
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
