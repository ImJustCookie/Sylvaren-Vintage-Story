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
        Find([.. cut], [.. hurt], owed > 0);
        hurt.Clear();
        cut.Clear();
        owed = 0;
    }

    // a dead tree falls the same, it only has no leaves left
    void Find(List<BlockPos> cut, List<(int Seed, int Height, string Color, BlockPos Foot)> trees, bool drops)
    {
        var world = api.World.GetBlockAccessor(false, false, false);
        TyronThreadPool.QueueTask(() =>
        {
            var at = new BlockPos(cut[0].dimension);
            Block BlockAt((int X, int Y, int Z) cell) => world.GetBlock(at.Set(cell.X, cell.Y, cell.Z));
            var here = cut.Select(pos => (pos.X, pos.Y, pos.Z)).ToHashSet();
            var logs = Fall.Logs(here, cell => IsWood(BlockAt(cell)), cell => Land.Holds(BlockAt(cell)));
            here.UnionWith(logs);
            var leaves = trees.Select(tree =>
            {
                var foot = tree.Foot;
                var wood = new Wood(new Skeleton(tree.Seed), tree.Height).On(Land.GroundUnder(world, foot));
                var gone = here.Select(log => (log.X - foot.X, log.Y - foot.Y, log.Z - foot.Z)).ToHashSet();
                return (tree.Color, Foot: foot, Blocks: Fall.Leaves(wood, new Leaves(wood), gone));
            }).ToList();
            api.Event.EnqueueMainThreadTask(() =>
            {
                BringDown(logs, drops);
                foreach (var tree in leaves) Shed(new AethornBlocks(api.World, tree.Color), tree.Foot, tree.Blocks);
            }, "sylvaren-fell");
        }, "sylvaren-fell");
    }

    static bool IsWood(Block block) => block is BlockAethornWood or BlockHeart;

    void BringDown(IReadOnlyList<(int X, int Y, int Z)> loose, bool drops)
    {
        if (loose.Count >= LoudFrom) api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/treefell"), loose[^1].X, loose[loose.Count / 2].Y, loose[^1].Z, null, false, 64);
        Slowly(loose, LogsAtOnce, logs =>
        {
            var fallen = new List<BlockPos>();
            foreach (var log in logs)
            {
                var at = new BlockPos(log.X, log.Y, log.Z, 0);
                var block = api.World.BlockAccessor.GetBlock(at);
                if (!IsWood(block)) continue;
                if (block is BlockAethornWood) fallen.Add(at);
                api.World.BlockAccessor.SetBlock(0, at);
            }
            if (drops) Drop(fallen.Count, fallen);
        });
    }

    void Shed(AethornBlocks blocks, BlockPos foot, IReadOnlyList<(int X, int Y, int Z)> loose) => Slowly(loose, loose.Count / LeafSteps + 1, leaves =>
    {
        foreach (var leaf in leaves)
        {
            var at = foot.AddCopy(leaf.X, leaf.Y, leaf.Z);
            var block = api.World.BlockAccessor.GetBlock(at);
            // in bulk, the players would keep its light
            if (blocks.Owns(block) && !IsWood(block)) (block.LightHsv[2] > 0 ? api.World.BlockAccessor : api.World.BulkBlockAccessor).SetBlock(0, at);
        }
        api.World.BulkBlockAccessor.Commit();
    });

    void Slowly(IReadOnlyList<(int X, int Y, int Z)> all, int atOnce, System.Action<IEnumerable<(int X, int Y, int Z)>> take)
    {
        if (all.Count == 0) return;
        int done = 0;
        long ticking = 0;
        ticking = api.Event.RegisterGameTickListener(_ =>
        {
            take(all.Skip(done).Take(atOnce));
            if ((done += atOnce) >= all.Count) api.Event.UnregisterGameTickListener(ticking);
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
