using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// the axe takes 2500 blocks at most and only upwards, the rest of what it loosens comes down here
public class Felling : ModSystem
{
    const int Settle = 500, Interval = 100;
    const int LogsAtOnce = 16, LeafSteps = 40, LoudFrom = 35;

    readonly HashSet<BlockEntityHeart> hearts = [];

    // known before the axe reaches their heart
    readonly HashSet<(int Seed, int Height, string Color, BlockPos Foot)> hurt = [];
    readonly List<BlockPos> cut = [];
    int owed;
    ICoreServerAPI api = null!;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    public override void StartServerSide(ICoreServerAPI api) => this.api = api;

    public void Add(BlockEntityHeart heart) => hearts.Add(heart);

    public void Remove(BlockEntityHeart heart) => hearts.Remove(heart);

    public BlockEntityHeart? HeartOf(Bond bond) => hearts.FirstOrDefault(heart => heart.Foot is { } foot && bond.IsWith(foot));

    public (BlockEntityHeart Heart, BarkFace Face)? BarkAt(BlockSelection? looked) => BlockEntityHeart.BarkAt(api.World, looked, hearts);

    public void Cut(BlockPos pos, bool drops)
    {
        if (cut.Count == 0) api.Event.RegisterCallback(_ => Settled(), Settle);
        cut.Add(pos.Copy());
        if (drops) owed++;
        foreach (var heart in hearts)
            if (heart is { IsWhole: true, Foot: { } foot } && foot.HorDistanceSqTo(pos.X, pos.Z) < heart.Height * heart.Height) hurt.Add((heart.Seed, heart.Height, heart.Block.Variant["color"], foot));
    }

    void Settled()
    {
        Drop(owed, cut);
        bool drops = owed > 0;
        foreach (var tree in hurt) Find(tree.Seed, tree.Height, new AethornBlocks(api.World, tree.Color), tree.Foot, [.. cut], drops);
        hurt.Clear();
        cut.Clear();
        owed = 0;
    }

    void Find(int seed, int height, AethornBlocks blocks, BlockPos foot, List<BlockPos> cut, bool drops)
    {
        var world = api.World.GetBlockAccessor(false, false, false);
        TyronThreadPool.QueueTask(() =>
        {
            var wood = new Wood(new Skeleton(seed), height).On(Land.GroundUnder(world, foot));
            var at = foot.Copy();
            var standing = wood.Logs.Where(log => blocks.IsWood(world.GetBlock(at.Set(foot.X + log.X, foot.Y + log.Y, foot.Z + log.Z)))).ToHashSet();
            var here = cut.Select(pos => (pos.X - foot.X, pos.Y - foot.Y, pos.Z - foot.Z)).Where(wood.Logs.Contains).ToHashSet();
            var fall = new Fall(wood, new Leaves(wood), standing, here);
            api.Event.EnqueueMainThreadTask(() => BringDown(fall, blocks, foot, drops), "sylvaren-fell");
        }, "sylvaren-fell");
    }

    void BringDown(Fall fall, AethornBlocks blocks, BlockPos foot, bool drops)
    {
        var (logs, leaves) = (new Queue<(int X, int Y, int Z)>(fall.Logs), new Queue<(int X, int Y, int Z)>(fall.Leaves));
        if (logs.Count >= LoudFrom) api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/treefell"), foot.X, foot.Y + logs.Peek().Y / 2, foot.Z, null, false, 64);
        int batch = leaves.Count / LeafSteps + 1;
        long ticking = 0;
        ticking = api.Event.RegisterGameTickListener(_ =>
        {
            var world = api.World.BlockAccessor;
            var fallen = new List<BlockPos>();
            for (int n = 0; n < LogsAtOnce && logs.TryDequeue(out var log); n++)
            {
                var at = foot.AddCopy(log.X, log.Y, log.Z);
                var block = world.GetBlock(at);
                if (!blocks.IsWood(block)) continue;
                if (block is BlockAethornWood) fallen.Add(at);
                world.SetBlock(0, at);
            }
            if (drops) Drop(fallen.Count, fallen);
            for (int n = 0; n < batch && leaves.TryDequeue(out var leaf); n++)
            {
                var at = foot.AddCopy(leaf.X, leaf.Y, leaf.Z);
                var block = world.GetBlock(at);
                // in bulk, the players would keep its light
                if (blocks.Owns(block) && !blocks.IsWood(block)) (block.LightHsv[2] > 0 ? world : api.World.BulkBlockAccessor).SetBlock(0, at);
            }
            api.World.BulkBlockAccessor.Commit();
            if (logs.Count + leaves.Count == 0) api.Event.UnregisterGameTickListener(ticking);
        }, Interval);
    }

    // in stacks, a giant would leave thousands of items
    void Drop(int logs, List<BlockPos> from)
    {
        var log = api.World.GetBlock(new AssetLocation("sylvaren", "aethornlog-ud"))!;
        for (int left = logs; left > 0; left -= log.MaxStackSize)
            api.World.SpawnItemEntity(new ItemStack(log, System.Math.Min(left, log.MaxStackSize)), from[(int)((long)(from.Count - 1) * left / logs)].ToVec3d().Add(0.5, 0.5, 0.5));
    }
}
