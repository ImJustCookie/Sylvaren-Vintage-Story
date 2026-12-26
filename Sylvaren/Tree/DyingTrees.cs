using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// a tree without its heart keeps its wood, its leaves go from the top down
public class DyingTrees : ModSystem
{
    const string SaveKey = "sylvaren:dying";
    const int Interval = 100, Steps = 100;

    // saved with the world: a stop or an empty land only puts it off
    readonly HashSet<DeadTree> left = [], busy = [];
    ICoreServerAPI api = null!;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.SaveGameLoaded += () => left.UnionWith(api.WorldManager.SaveGame.GetData<List<DeadTree>>(SaveKey) ?? []);
        api.Event.GameWorldSave += () => api.WorldManager.SaveGame.StoreData(SaveKey, left.ToList());
        api.Event.RegisterGameTickListener(_ => BareNext(), 500);
    }

    public void Add(int seed, int height, string color, BlockPos foot) => left.Add(new() { Seed = seed, Height = height, Color = color, X = foot.X, Y = foot.Y, Z = foot.Z });

    void BareNext()
    {
        foreach (var tree in left.Where(tree => !busy.Contains(tree) && IsLoaded(tree)).ToList())
        {
            busy.Add(tree);
            TyronThreadPool.QueueTask(() =>
            {
                var wood = new Wood(new Skeleton(tree.Seed), tree.Height);
                var leaves = new Queue<(int X, int Y, int Z)>(new Leaves(wood).Blocks.Concat(wood.Twigs).OrderByDescending(at => at.Y));
                api.Event.EnqueueMainThreadTask(() => Bare(tree, leaves), "sylvaren-bare");
            }, "sylvaren-bare");
        }
    }

    void Bare(DeadTree tree, Queue<(int X, int Y, int Z)> leaves)
    {
        var foot = tree.Foot;
        int batch = leaves.Count / Steps + 1;
        long ticking = 0;
        ticking = api.Event.RegisterGameTickListener(_ =>
        {
            var world = api.World.BlockAccessor;
            var bulk = api.World.BulkBlockAccessor;
            for (int n = 0; n < batch && leaves.TryDequeue(out var next); n++)
            {
                var at = foot.AddCopy(next.X, next.Y, next.Z);
                var leaf = world.GetBlock(at);
                if (leaf.FirstCodePart() != "aethornleaves" || leaf.Variant["color"] != tree.Color) continue;
                // in bulk, the players would keep its light
                (leaf.LightHsv[2] > 0 ? world : bulk).SetBlock(0, at);
            }
            bulk.Commit();
            if (leaves.Count > 0) return;
            api.Event.UnregisterGameTickListener(ticking);
            busy.Remove(tree);
            if (IsLoaded(tree)) left.Remove(tree);
        }, Interval);
    }

    // the land under its whole crown
    bool IsLoaded(DeadTree tree)
    {
        const int size = GlobalConstants.ChunkSize;
        int wide = tree.Height * 2 / 3 + 1;
        for (int x = (tree.X - wide) / size; x <= (tree.X + wide) / size; x++)
            for (int z = (tree.Z - wide) / size; z <= (tree.Z + wide) / size; z++)
                if (api.World.BlockAccessor.GetChunk(x, tree.Y / size, z) == null) return false;
        return true;
    }
}
