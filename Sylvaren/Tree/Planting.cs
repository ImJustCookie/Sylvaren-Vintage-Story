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

    public static void Plant(ICoreServerAPI api, int seed, int height, string color, BlockPos foot, Action onTooTight)
    {
        var blocks = new AethornBlocks(api.World, color);
        var land = Land.Around(api.World, foot);
        TyronThreadPool.QueueTask(() =>
        {
            var wood = new Wood(new Skeleton(seed), height);
            var room = new Room(wood, new Leaves(wood), land);
            var work = room.IsTight ? null : InOrder(blocks, room);
            api.Event.EnqueueMainThreadTask(() =>
            {
                if (work == null) onTooTight();
                else Place(api, seed, height, foot, work);
            }, "sylvaren-plant");
        }, "sylvaren-plant");
    }

    static Queue<((int X, int Y, int Z) At, int Block)> InOrder(AethornBlocks blocks, Room room)
    {
        var (wood, leaves, place) = (room.Wood, room.Leaves, room.Heart!);
        var glow = new Glow(wood, leaves);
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
                if (Land.SiteOf(world.GetBlock(at)) != Site.Free) continue;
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
}
