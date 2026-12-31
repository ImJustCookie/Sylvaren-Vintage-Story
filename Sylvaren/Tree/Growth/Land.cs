using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

static class Land
{
    static readonly HashSet<string> natural =
    [
        "soil", "farmland", "forestfloor", "bonysoil", "peat", "rawclay", "gravel", "dirtygravel", "muddygravel", "sludgygravel", "regolith", "sand", "sandwavy",
        "rock", "crackedrock", "ore", "crystal", "stalagsection", "meteorite", "termitemound", "lakeice", "glacierice", "packedglacierice",
        "packeddirt", "drypackeddirt", "stonepath", "stonepathfullblock", "stonepathslab", "stonepathstairs", "woodenpath",
        "crop", "deadcrop", "pumpkin", "pineapple", "sapling", "fruitingbush", "fruitingbushcutting", "bigberrybush", "smallberrybush", "fruittree",
        "bamboo", "ferntree", "saguarocactus", "wildbeehive", "carcass", "drycarcass", "bonyremains", "seashell",
        "aethornwood", "aethornleaves", "aethornheart", "aethornheartpart", "aethorncutting",
    ];

    static readonly HashSet<string> hung = ["ladder", "torch", "torchholder", "lantern", "sign", "candle", "oillamp"];

    public static Site SiteOf(Block block)
    {
        if (block.Id == 0) return Site.Free;
        string kind = block.FirstCodePart();
        if (block.IsLiquid() || natural.Contains(kind) || kind.StartsWith("log") && block.Variant["type"] is "grown" or "resin" or "resinharvested") return Site.Natural;
        if (hung.Contains(kind)) return Site.Hung;
        if (block.EntityClass != null || block.Variant["type"] == "placed") return Site.Built;
        bool isWild = block.BlockMaterial == EnumBlockMaterial.Leaves || block.BlockMaterial is EnumBlockMaterial.Plant or EnumBlockMaterial.Snow && block.Replaceable >= 1000 || block.Replaceable >= 6000;
        return isWild ? Site.Free : Site.Built;
    }

    public static bool IsDeepSnow(Block block) => block.FirstCodePart() == "snowblock";

    public static bool IsWater(Block block) => block.IsLiquid() && block.BlockMaterial == EnumBlockMaterial.Water;

    public static bool CanHoldTree(Block block) => IsGround(block) || SiteOf(block) == Site.Built;

    static bool IsGround(Block block) => IsDeepSnow(block)
        || SiteOf(block) == Site.Natural && block.BlockMaterial is EnumBlockMaterial.Soil or EnumBlockMaterial.Sand or EnumBlockMaterial.Gravel or EnumBlockMaterial.Stone or EnumBlockMaterial.Ore or EnumBlockMaterial.Ice;

    public static BlockPos SurfaceAt(IBlockAccessor blocks, BlockPos at)
    {
        var foot = at.Copy();
        while (IsGround(blocks.GetBlock(foot)) && foot.Y < blocks.MapSizeY - 1) foot.Up();
        while (SiteOf(blocks.GetBlock(foot.DownCopy())) == Site.Free && foot.Y > 1) foot.Down();
        return foot;
    }

    public static System.Func<int, int, int?> GroundAround(IBlockAccessor blocks, BlockPos foot)
    {
        var at = foot.Copy();
        return (x, z) =>
        {
            for (int y = Footing.HighestRoot - 1; y >= -Footing.DeepestFoot; y--)
            {
                var block = blocks.GetBlock(at.Set(foot.X + x, foot.Y + y, foot.Z + z));
                if (block.Id == 0) continue;
                if (IsGround(block)) return y + 1;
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
