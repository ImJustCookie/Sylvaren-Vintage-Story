using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// sets a whole tree down from the foot outwards, a little at a time
static class Planting
{
    const int Interval = 50, PerTick = 100;

    // light has to be there before the leaves it falls on
    const int LightAhead = 7;

    public static void Plant(ICoreServerAPI api, int seed, int height, string color, BlockPos foot)
    {
        var blocks = new AethornBlocks(api.World, color);
        TyronThreadPool.QueueTask(() =>
        {
            var work = InOrder(blocks, seed, height);
            api.Event.EnqueueMainThreadTask(() => Place(api, seed, height, foot, work), "sylvaren-plant");
        }, "sylvaren-plant");
    }

    static Queue<((int X, int Y, int Z) At, int Block)> InOrder(AethornBlocks blocks, int seed, int height)
    {
        var wood = new Wood(new Skeleton(seed), height);
        var leaves = new Leaves(wood);
        var glow = new Glow(wood, leaves);
        var place = HeartPlace.Find(wood, leaves)[0];
        var heart = place.Blocks.ToDictionary(at => at, at => at == place.At ? blocks.Heart(place) : blocks.HeartPart);
        var all = wood.Logs.Select(at => (At: at, Block: heart.TryGetValue(at, out int part) ? part : blocks.Trunk(wood.Logs, at)))
            .Concat(wood.Twigs.Select(at => (At: at, Block: blocks.Branchy)))
            .Concat(leaves.Blocks.Select(at => (At: at, Block: glow.Blocks.Contains(at) ? blocks.Lit : blocks.Plain)));
        return new(all.Where(next => next.At.Y >= 0).OrderBy(next => Far(next.At) - (next.Block == blocks.Lit ? LightAhead : 0)));
    }

    static double Far((int X, int Y, int Z) at) => Math.Sqrt(at.X * at.X + at.Y * at.Y + at.Z * at.Z);

    static void Place(ICoreServerAPI api, int seed, int height, BlockPos foot, Queue<((int X, int Y, int Z) At, int Block)> work)
    {
        long ticking = 0;
        BlockPos? heart = null;
        ticking = api.Event.RegisterGameTickListener(_ =>
        {
            var world = api.World.BlockAccessor;
            var bulk = api.World.BulkBlockAccessor;
            // killed before it was whole
            if (heart != null && world.GetBlockEntity(heart) is not BlockEntityHeart) work.Clear();
            for (int n = 0; n < PerTick && work.TryDequeue(out var next); n++)
            {
                var at = foot.AddCopy(next.At.X, next.At.Y, next.At.Z);
                if (!GivesWay(world.GetBlock(at))) continue;
                // in bulk, its light never reaches the players
                (api.World.GetBlock(next.Block).LightHsv[2] > 0 ? world : bulk).SetBlock(next.Block, at);
                if (world.GetBlockEntity(at) is not BlockEntityHeart placed) continue;
                placed.Begin(seed, height, foot);
                heart = at;
            }
            bulk.Commit();
            if (work.Count == 0) api.Event.UnregisterGameTickListener(ticking);
        }, Interval);
    }

    static bool GivesWay(Block block) => block.Id == 0 || block.Replaceable >= 6000 && !block.IsLiquid();
}
