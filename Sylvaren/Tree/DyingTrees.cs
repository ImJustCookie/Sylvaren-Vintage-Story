using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// a tree without its heart keeps its wood, its leaves and the land around go from the heart outwards
public class DyingTrees : ModSystem
{
    const string SaveKey = "sylvaren:dying";
    const int Interval = 50, Most = 900;

    // seconds between neighbours
    const float Ragged = 0.7f;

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
        Queue<((int X, int Y, int Z) At, float When)>? leaves = null;
        TyronThreadPool.QueueTask(() =>
        {
            var found = LeavesOf(tree);
            api.Event.EnqueueMainThreadTask(() => leaves = found, "sylvaren-bare");
        }, "sylvaren-bare");
        var ground = new Withering(api.World, tree);
        long began = api.World.ElapsedMilliseconds, ticking = 0;
        ticking = api.Event.RegisterGameTickListener(_ =>
        {
            float seconds = (api.World.ElapsedMilliseconds - began) / 1000f;
            var bulk = api.World.BulkBlockAccessor;
            ground.SpreadTo(bulk, DeathWave.Front(seconds, tree.Height));
            for (int n = 0; n < Most && leaves?.TryPeek(out var next) == true && next.When <= seconds; n++) Bare(tree, bulk, leaves.Dequeue().At);
            bulk.Commit();
            if (leaves is not { Count: 0 } || !ground.IsOver) return;
            api.Event.UnregisterGameTickListener(ticking);
            busy.Remove(tree);
            if (IsLoaded(tree)) left.Remove(tree);
        }, Interval);
    }

    static Queue<((int X, int Y, int Z) At, float When)> LeavesOf(DeadTree tree)
    {
        var wood = new Wood(new Skeleton(tree.Seed), tree.Height);
        var all = new Leaves(wood).Blocks.Concat(wood.Twigs).Select(at => (At: at, Far: MathF.Sqrt(at.X * at.X + at.Y * at.Y + at.Z * at.Z))).ToList();
        float nearest = all.Min(leaf => leaf.Far), furthest = all.Max(leaf => leaf.Far);
        return new(all.Select(leaf => (leaf.At, When: DeathWave.When((leaf.Far - nearest) / (furthest - nearest), tree.Height) + Ragged * Cell.Noise(tree.Seed, leaf.At.X, leaf.At.Y, leaf.At.Z, 7))).OrderBy(leaf => leaf.When));
    }

    void Bare(DeadTree tree, IBulkBlockAccessor bulk, (int X, int Y, int Z) at)
    {
        var world = api.World.BlockAccessor;
        var pos = tree.Foot.AddCopy(at.X, at.Y, at.Z);
        var leaf = world.GetBlock(pos);
        if (leaf.FirstCodePart() != "aethornleaves" || leaf.Variant["color"] != tree.Color) return;
        // in bulk, the players would keep its light
        (leaf.LightHsv[2] > 0 ? world : bulk).SetBlock(0, pos);
    }

    // the land under its whole crown
    bool IsLoaded(DeadTree tree) => Land.IsLoaded(api.World.BlockAccessor, tree.Foot, DeathWave.Reach(tree.Height));
}
