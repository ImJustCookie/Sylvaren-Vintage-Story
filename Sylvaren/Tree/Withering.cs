using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace Sylvaren.Tree;

// the land dies with its tree, from the trunk outwards: wild soil and wild plants, never what is grown or built
sealed class Withering
{
    readonly IWorldAccessor world;
    readonly DeadTree tree;
    readonly BlockPos foot;
    readonly int reach;
    readonly LandClaim[] claims;
    readonly Queue<(int X, int Z)> left;

    public Withering(IWorldAccessor world, DeadTree tree)
    {
        (this.world, this.tree, foot, reach) = (world, tree, tree.Foot, DeathWave.Reach(tree.Height));
        claims = ClaimsAt(foot);
        left = new(from x in Enumerable.Range(-reach, 2 * reach + 1)
                   from z in Enumerable.Range(-reach, 2 * reach + 1)
                   let far = x * x + z * z
                   where far < reach * reach
                   orderby far
                   select (x, z));
    }

    public bool IsOver => left.Count == 0;

    public void SpreadTo(IBulkBlockAccessor bulk, float front)
    {
        while (left.TryPeek(out var next) && next.X * next.X + next.Z * next.Z <= front * front)
        {
            left.Dequeue();
            Wither(bulk, next.X, next.Z);
        }
    }

    void Wither(IBulkBlockAccessor bulk, int x, int z)
    {
        var blocks = world.BlockAccessor;
        var at = foot.AddCopy(x, Footing.Highest, z);
        for (int down = Footing.Highest + Footing.Deepest; down > 0 && IsUnder(blocks, at); down--) at.Down();
        if (Barren.GrassAt(tree.Seed, x, z, reach) is not { } grass || GrassOn(blocks.GetBlock(at)) is not { } now || IsRaised(at) || ClaimsAt(at).Except(claims).Any()) return;
        if (grass < now && world.GetBlock(new AssetLocation($"forestfloor-{grass}")) is { } dead) bulk.SetBlock(dead.Id, at);
        var above = at.UpCopy();
        var plant = blocks.GetBlock(above);
        if (!IsWild(plant)) return;
        if (Barren.Kills(tree.Seed, x, z, grass)) bulk.SetBlock(0, above);
        else if (plant.FirstCodePart() == "tallgrass" && grass < Barren.MostGrass && world.GetBlock(plant.CodeWithVariant("tallgrass", "veryshort")) is { } low) bulk.SetBlock(low.Id, above);
    }

    // the land dies under the tree's own wood and under chalk too
    static bool IsUnder(IBlockAccessor blocks, BlockPos at)
    {
        var block = blocks.GetBlock(at);
        // a circle is three blocks wide
        if (block is BlockMultiblock part) block = blocks.GetBlock(at.AddCopy(part.OffsetInv));
        return Land.SiteOf(block) == Site.Free || block.FirstCodePart() is "aethornwood" or "aethornheart" or "aethornheartpart" or "chalk" or "circle";
    }

    // null for what does not die
    static int? GrassOn(Block ground) => ground.FirstCodePart() switch
    {
        "soil" when Barren.IsWild(ground.Variant["fertility"]) => Barren.MostGrass + 1,
        "forestfloor" => ground.Variant["grass"].ToInt(),
        _ => null,
    };

    // a dirt hut is above the land as it was made
    bool IsRaised(BlockPos at)
    {
        const int size = GlobalConstants.ChunkSize;
        return world.BlockAccessor.GetMapChunkAtBlockPos(at) is not { } map || at.Y > map.WorldGenTerrainHeightMap[at.Z % size * size + at.X % size];
    }

    static bool IsWild(Block plant) => plant.FirstCodePart() is "tallgrass" or "flower" or "fern" or "tallfern" or "herb" or "mushroom";

    LandClaim[] ClaimsAt(BlockPos at) => world.Claims.Get(at) ?? [];
}
