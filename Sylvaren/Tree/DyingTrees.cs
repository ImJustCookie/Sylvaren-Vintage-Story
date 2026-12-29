using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// a tree without its heart keeps its wood, the land around goes from the heart outwards and its crown thins out
public class DyingTrees : ModSystem
{
    const string SaveKey = "sylvaren:dying";
    const int Interval = 50, Most = 4000;

    // a crown is drawn again each time
    const int LeavesEvery = 6;

    // saved with the world: a stop or an empty land only puts it off
    readonly HashSet<DeadTree> left = [], busy = [];
    ICoreServerAPI api = null!;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.SaveGameLoaded += () => left.UnionWith(api.WorldManager.SaveGame.GetData<List<DeadTree>>(SaveKey) ?? []);
        api.Event.GameWorldSave += () => api.WorldManager.SaveGame.StoreData(SaveKey, left.ToList());
        api.Event.RegisterGameTickListener(_ => DieNext(), 500);
    }

    public void Add(int seed, int height, string color, BlockPos foot)
    {
        var tree = new DeadTree { Seed = seed, Height = height, Color = color, X = foot.X, Y = foot.Y, Z = foot.Z };
        if (left.Add(tree) && IsLoaded(tree)) Die(tree);
    }

    void DieNext()
    {
        foreach (var tree in left.Where(tree => !busy.Contains(tree) && IsLoaded(tree)).ToList()) Die(tree);
    }

    // the leaves are sought while the ground already dies, and catch up
    void Die(DeadTree tree)
    {
        busy.Add(tree);
        Queue<((int X, int Y, int Z) At, float When, bool IsGone)>? leaves = null;
        TyronThreadPool.QueueTask(() =>
        {
            var found = LeavesOf(tree);
            api.Event.EnqueueMainThreadTask(() => leaves = found, "sylvaren-bare");
        }, "sylvaren-bare");
        var ground = new Withering(api.World, tree);
        long began = api.World.ElapsedMilliseconds, ticking = 0;
        int ticks = 0;
        ticking = api.Event.RegisterGameTickListener(_ =>
        {
            float seconds = (api.World.ElapsedMilliseconds - began) / 1000f;
            var bulk = api.World.BulkBlockAccessor;
            ground.SpreadTo(bulk, DeathWave.Front(seconds, tree.Height));
            if (++ticks % LeavesEvery == 0)
                for (int n = 0; n < Most && leaves?.TryPeek(out var next) == true && next.When <= seconds; n++)
                {
                    leaves.Dequeue();
                    Shed(tree, bulk, next.At, next.IsGone);
                }
            bulk.Commit();
            if (leaves is not { Count: 0 } || !ground.IsOver) return;
            api.Event.UnregisterGameTickListener(ticking);
            busy.Remove(tree);
            if (IsLoaded(tree)) left.Remove(tree);
        }, Interval);
    }

    static Queue<((int X, int Y, int Z) At, float When, bool IsGone)> LeavesOf(DeadTree tree)
    {
        var wood = new Wood(new Skeleton(tree.Seed), tree.Height);
        return new(Shedding.Of(wood, new Leaves(wood), tree.Seed, tree.Height));
    }

    void Shed(DeadTree tree, IBulkBlockAccessor bulk, (int X, int Y, int Z) at, bool isGone)
    {
        var world = api.World.BlockAccessor;
        var pos = tree.Foot.AddCopy(at.X, at.Y, at.Z);
        var leaf = world.GetBlock(pos);
        if (leaf.FirstCodePart() != "aethornleaves" || leaf.Variant["color"] != tree.Color) return;
        int left = isGone ? 0 : api.World.GetBlock(leaf.CodeWithVariant("type", leaf.Variant["type"] is "branchy" or "twig" ? "twig" : "thin"))!.Id;
        // in bulk, the players would keep its light
        (leaf.LightHsv[2] > 0 ? world : bulk).SetBlock(left, pos);
    }

    // the land under its whole crown
    bool IsLoaded(DeadTree tree) => Land.IsLoaded(api.World.BlockAccessor, tree.Foot, DeathWave.Reach(tree.Height));
}
