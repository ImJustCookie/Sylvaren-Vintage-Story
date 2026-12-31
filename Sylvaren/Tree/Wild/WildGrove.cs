using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

sealed class WildGrove(IWorldAccessor world, IWorldGenBlockAccessor land, BlockPos foot, int height)
{
    const int Size = GlobalConstants.ChunkSize;

    const int ColumnsAround = 46;

    const double CactusChance = 0.2;

    static readonly string[] grasses = ["veryshort", "short", "mediumshort", "medium", "tall", "verytall"];

    static readonly Dictionary<string, string[]> plants = new()
    {
        ["oak"] = ["flower-wilddaisy-free", "flower-bluebell-free", "fern-deerfern", "flower-cowparsley-free", "flower-catmint-free", "flower-lupine-purple-free", "flower-cornflower-free"],
        ["birch"] = ["flower-goldenpoppy-free", "flower-lilyofthevalley-free", "fern-cinnamonfern", "flower-cowparsley-free", "flower-forgetmenot-free", "flower-horsetail-free", "flower-redtopgrass-free"],
        ["yew"] = ["flower-heather-free", "flower-lilyofthevalley-free", "fern-eaglefern", "flower-lupine-blue-free", "flower-horsetail-free", "flower-westerngorse-free", "flower-ghostpipewhite-free"],
        ["blood"] = ["flower-orangemallow-free", "flower-redtopgrass-free", "flower-mugwort-free", "flower-goldenpoppy-free", "flower-daffodil-free"],
        ["bone"] = ["flower-westerngorse-free", "flower-redtopgrass-free", "barrelcactus-normal", "flower-woad-free", "silvertorchcactus", "flower-orangemallow-free"],
        ["night"] = ["flower-heather-free", "flower-edelweiss-free", "fern-eaglefern", "flower-lupine-purple-free", "flower-horsetail-free", "flower-woad-free"],
        ["silver"] = ["flower-edelweiss-free", "flower-forgetmenot-free", "flower-lupine-white-free", "fern-eaglefern", "flower-lupine-blue-free", "flower-ghostpipewhite-free"],
    };

    readonly int reach = Math.Min(ColumnsAround, Grove.Reach(height));

    public void Sow(string color, int seed)
    {
        var sown = plants[color].Select(BlockOf).ToArray();
        var kinds = sown.Concat(LocalFlowers.Around(world, land, foot, seed, sown)).ToArray();
        var grass = grasses.Select(tall => BlockOf($"tallgrass-{tall}-free")).ToArray();
        var soil = BlockOf("soil-low-sparse");
        var garden = new Overgrowth(seed, height, reach);
        for (int x = -reach; x <= reach; x++)
            for (int z = -reach; z <= reach; z++)
            {
                if (!garden.IsGrown(x, z) || Surface(x, z) is not { } at) continue;
                var there = land.GetBlock(at);
                if (there.Id != 0 && there.FirstCodePart() != "tallgrass" || land.GetBlock(at, BlockLayersAccess.Fluid).Id != 0) continue;
                var plant = garden.PlantAt(x, z, kinds.Length) is { } kind ? kinds[kind] : null;
                if (plant != null && IsCactus(plant) && Cell.Noise(seed, x, 1, z, 9) > CactusChance) plant = null;
                plant ??= grass[garden.GrassAt(x, z)];
                if (plant != null && CanGrow(plant, at.DownCopy())) land.SetBlock(plant.Id, at);
            }

        bool CanGrow(Block plant, BlockPos under)
        {
            var ground = land.GetBlock(under);
            bool isSand = ground.BlockMaterial == EnumBlockMaterial.Sand;
            if (IsCactus(plant)) return isSand;
            if (soil == null || !isSand && !Land.IsDeepSnow(ground)) return ground.Fertility > 0;
            land.SetBlock(soil.Id, under);
            return true;
        }
    }

    static bool IsCactus(Block plant) => plant.FirstCodePart() is "barrelcactus" or "silvertorchcactus";

    Block? BlockOf(string code) => world.GetBlock(new AssetLocation(code));

    BlockPos? Surface(int x, int z)
    {
        var (atX, atZ) = (foot.X + x, foot.Z + z);
        if (land.GetMapChunk(atX / Size, atZ / Size) is not { } map) return null;
        return new BlockPos(atX, map.WorldGenTerrainHeightMap[atZ % Size * Size + atX % Size] + 1, atZ, foot.dimension);
    }
}
