using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.ServerMods;
using Vintagestory.ServerMods.NoObf;

namespace Sylvaren.Tree;

static class LocalFlowers
{
    public static IEnumerable<Block> Around(IWorldAccessor world, IWorldGenBlockAccessor land, BlockPos foot, int seed, IEnumerable<Block?> sown)
    {
        if (world.Api.ModLoader.GetModSystem<GenVegetationAndPatches>()?.bpc is not { PatchesNonTree: { } patches } game) return [];
        if (land.GetMapChunk(foot.X / GlobalConstants.ChunkSize, foot.Z / GlobalConstants.ChunkSize)?.MapRegion is not { } region) return [];
        int climate = At(region.ClimateMap);
        float forest = (At(region.ForestMap) & 0xFF) / 255f, shrubs = (At(region.ShrubMap) & 0xFF) / 255f;
        var air = world.GetBlock(0);
        var flowers = patches
            .Where(patch => patch.Placement is EnumBlockPatchPlacement.OnSurface or EnumBlockPatchPlacement.OnSurfacePlusUnderTrees
                && game.IsPatchSuitableAt(patch, air, land.MapSizeY, climate, foot.Y, forest, shrubs))
            .SelectMany(patch => patch.Blocks)
            .Where(block => block.BlockMaterial == EnumBlockMaterial.Plant && Garden.IsFlower(block))
            .ToLookup(block => KindOf(block)!);
        return Overgrowth.Locals(seed, flowers.Select(kind => kind.Key), sown.OfType<Block>().Select(KindOf).OfType<string>()).Select(kind => flowers[kind].ElementAt(seed % flowers[kind].Count()));

        int At(IntDataMap2D map) => map.GetUnpaddedColorLerpedForNormalizedPos((float)(foot.X % land.RegionSize) / land.RegionSize, (float)(foot.Z % land.RegionSize) / land.RegionSize);
    }

    static string? KindOf(Block block) => Garden.LifeOf(block) is (Life.Flower, { } kind) ? kind : null;
}
