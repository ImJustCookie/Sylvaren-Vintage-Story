using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// what already grows there, much thicker around a wild tree, and a few of its own: what a player's garden could be
sealed class WildGrove(IWorldAccessor world, IWorldGenBlockAccessor land, BlockPos foot, int height)
{
    const int Size = GlobalConstants.ChunkSize;

    // the columns around, no further
    const int Widest = 46;

    // the snow melts near the trunk, then only under the flowers, then not at all
    const double Thawed = 0.22, Frozen = 0.45;

    const double MushroomChance = 0.1, CactusChance = 0.2;

    static readonly Dictionary<string, string[]> own = new()
    {
        ["oak"] = ["flower-wilddaisy-free", "flower-bluebell-free"],
        ["birch"] = ["flower-goldenpoppy-free", "flower-lilyofthevalley-free"],
        ["yew"] = ["flower-forgetmenot-free", "flower-lilyofthevalley-free"],
        ["blood"] = ["flower-orangemallow-free", "flower-goldenpoppy-free"],
        ["bone"] = ["flower-westerngorse-free", "barrelcactus-normal"],
        ["night"] = ["flower-heather-free", "flower-edelweiss-free"],
        ["silver"] = ["flower-edelweiss-free", "flower-forgetmenot-free"],
    };

    readonly int reach = Math.Min(Widest, Grove.Reach(height));

    public void Sow(string color, int seed)
    {
        var mine = own[color].Select(BlockOf).OfType<Block>().ToList();
        var found = Growing();
        var mushrooms = found.Where(IsMushroom).ToList();
        var plants = found.Where(plant => !IsMushroom(plant)).OrderBy(plant => plant.Id).ToList();
        if (plants.Count == 0) plants = mine;
        double circle = Undergrowth.CircleOf(reach);
        var (grass, thawed) = (BlockOf("tallgrass-veryshort-free"), BlockOf("soil-low-none"));
        for (int x = -reach; x <= reach; x++)
            for (int z = -reach; z <= reach; z++)
            {
                double far = Math.Sqrt(x * x + z * z);
                if (far >= reach || Surface(x, z) is not { } at) continue;
                var there = land.GetBlock(at);
                bool isGrass = there.FirstCodePart() == "tallgrass";
                if (there.Id != 0 && !isGrass || land.GetBlock(at, BlockLayersAccess.Fluid).Id != 0) continue;
                var sown = Undergrowth.IsOnCircle(seed, x, z, reach) ? OnCircle(x, z)
                    : Undergrowth.HasFlower(seed, x, z, far / reach) ? Pick(far < circle ? mine : plants, x, z) : null;
                var under = at.DownCopy();
                if (Land.IsDeepSnow(land.GetBlock(under)))
                {
                    if (thawed == null || far > reach * (sown == null ? Thawed : Frozen)) continue;
                    land.SetBlock(thawed.Id, under);
                }
                if (sown != null && CanGrow(sown, land.GetBlock(under))) land.SetBlock(sown.Id, at);
                // long grass would hide them
                else if (isGrass && grass != null) land.SetBlock(grass.Id, at);
            }

        Block? OnCircle(int x, int z)
        {
            double luck = Cell.Noise(seed, x, 1, z, 9);
            if (mushrooms.Count > 0 && luck < MushroomChance) return Pick(mushrooms, x, z);
            var plant = Pick(plants, x, z);
            return IsCactus(plant) && luck > CactusChance ? null : plant;
        }

        Block Pick(List<Block> kinds, int x, int z) => kinds[Undergrowth.KindOf(seed, x, z, kinds.Count)];
    }

    static bool IsMushroom(Block plant) => plant.FirstCodePart() == "mushroom";

    static bool IsCactus(Block plant) => plant.FirstCodePart() is "barrelcactus" or "silvertorchcactus";

    // on poor ground only what was already found on it
    bool CanGrow(Block plant, Block ground) => (IsCactus(plant) ? ground.BlockMaterial == EnumBlockMaterial.Sand : ground.Fertility > 0) || grounds.TryGetValue(plant.Id, out string? known) && known == ground.FirstCodePart();

    readonly Dictionary<int, string> grounds = [];

    List<Block> Growing()
    {
        var kinds = new List<Block>();
        for (int x = -Widest; x <= Widest; x++)
            for (int z = -Widest; z <= Widest; z++)
            {
                if (Surface(x, z) is not { } at) continue;
                var block = land.GetBlock(at);
                if (block.EntityClass == null && (IsCactus(block) || Garden.LifeOf(block) is (Life.Flower or Life.WildPlant, _)) && grounds.TryAdd(block.Id, land.GetBlock(at.DownCopy()).FirstCodePart())) kinds.Add(block);
            }
        return kinds;
    }

    Block? BlockOf(string code) => world.GetBlock(new AssetLocation(code));

    BlockPos? Surface(int x, int z)
    {
        var (atX, atZ) = (foot.X + x, foot.Z + z);
        if (land.GetMapChunk(atX / Size, atZ / Size) is not { } map) return null;
        return new BlockPos(atX, map.WorldGenTerrainHeightMap[atZ % Size * Size + atX % Size] + 1, atZ, foot.dimension);
    }
}
