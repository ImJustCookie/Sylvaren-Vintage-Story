using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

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
        for (int down = Footing.Highest + Footing.Deepest; down > 0 && Land.SiteOf(blocks.GetBlock(at)) == Site.Free; down--) at.Down();
        var ground = blocks.GetBlock(at);
        if (ground.FirstCodePart() != "soil" || IsRaised(at) || ClaimsAt(at).Except(claims).Any()) return;
        string soil = ground.Variant["fertility"], poorer = Barren.SoilAt(tree.Seed, x, z, reach, soil);
        bool dies = Barren.Kills(tree.Seed, x, z, reach);
        string grass = dies ? "none" : ground.Variant["grasscoverage"];
        if (world.GetBlock(ground.CodeWithVariants(["fertility", "grasscoverage"], [poorer, grass])) is { } bare && bare.Id != ground.Id) bulk.SetBlock(bare.Id, at);
        var above = at.UpCopy();
        if (dies && IsWild(blocks.GetBlock(above))) bulk.SetBlock(0, above);
    }

    // a dirt hut is above the land as it was made
    bool IsRaised(BlockPos at)
    {
        const int size = GlobalConstants.ChunkSize;
        return world.BlockAccessor.GetMapChunkAtBlockPos(at) is not { } map || at.Y > map.WorldGenTerrainHeightMap[at.Z % size * size + at.X % size];
    }

    static bool IsWild(Block plant) => plant.FirstCodePart() is "tallgrass" or "flower" or "fern" or "tallfern" or "herb" or "mushroom";

    LandClaim[] ClaimsAt(BlockPos at) => world.Claims.Get(at) ?? [];
}
