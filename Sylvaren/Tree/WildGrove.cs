using System;
using System.Collections.Generic;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// more of what already grows there around a wild tree: what a player's own garden could be
static class WildGrove
{
    const int Size = GlobalConstants.ChunkSize;

    // the columns around, no further
    const int Widest = 46;
    const int Around = 6, FewestInTuft = 4, MostInTuft = 10;

    public static void Sow(IWorldGenBlockAccessor land, BlockPos foot, int height, LCGRandom random)
    {
        var plants = Growing(land, foot);
        if (plants.Count == 0) return;
        int reach = Math.Min(Widest, Grove.Reach(height));
        for (int tufts = height + Around; tufts > 0; tufts--)
        {
            // as many of a rare kind as of a common one
            var (plant, ground) = plants[random.NextInt(plants.Count)];
            double turn = random.NextDouble() * Math.Tau, far = reach * Math.Sqrt(random.NextDouble());
            int x = foot.X + (int)(Math.Cos(turn) * far), z = foot.Z + (int)(Math.Sin(turn) * far);
            for (int left = random.NextInt(MostInTuft - FewestInTuft) + FewestInTuft; left > 0; left--)
            {
                var at = Surface(land, foot, x + random.NextInt(5) - 2, z + random.NextInt(5) - 2);
                if (at == null || land.GetBlock(at.DownCopy()).FirstCodePart() != ground || !GivesWay(land.GetBlock(at)) || land.GetBlock(at, BlockLayersAccess.Fluid).Id != 0) continue;
                land.SetBlock(plant.Id, at);
            }
        }
    }

    // each kind once, with the ground it was on
    static List<(Block Plant, string Ground)> Growing(IWorldGenBlockAccessor land, BlockPos foot)
    {
        var kinds = new Dictionary<int, (Block, string)>();
        for (int x = -Widest; x <= Widest; x++)
            for (int z = -Widest; z <= Widest; z++)
            {
                if (Surface(land, foot, foot.X + x, foot.Z + z) is not { } at) continue;
                var block = land.GetBlock(at);
                if (block.EntityClass == null && Garden.LifeOf(block) is (Life.Flower or Life.WildPlant, _)) kinds.TryAdd(block.Id, (block, land.GetBlock(at.DownCopy()).FirstCodePart()));
            }
        return [.. kinds.Values];
    }

    static BlockPos? Surface(IWorldGenBlockAccessor land, BlockPos foot, int x, int z)
    {
        if (Math.Abs(x - foot.X) > Widest || Math.Abs(z - foot.Z) > Widest || land.GetMapChunk(x / Size, z / Size) is not { } map) return null;
        return new BlockPos(x, map.WorldGenTerrainHeightMap[z % Size * Size + x % Size] + 1, z, foot.dimension);
    }

    static bool GivesWay(Block block) => block.Id == 0 || block.FirstCodePart() == "tallgrass";
}
