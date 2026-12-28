using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// only done if the block that was there still is
readonly record struct Step((int X, int Y, int Z) At, int Was, int Block);

// all that differs between a tree as it should be and the world
sealed class Shape
{
    // light has to be there before the leaves it falls on
    const int LightAhead = 1;

    // the trunk up to a little above its heart changes at once
    const int AboveHeart = 3;

    readonly AethornBlocks blocks;
    readonly IBlockAccessor world;
    readonly BlockPos foot, at;
    readonly HashSet<(int X, int Y, int Z)> old = [];
    readonly IReadOnlySet<(int X, int Y, int Z)> logs;

    // where the land is still nobody's, the game's trees are cut to make room
    readonly bool isWild;

    // from: the height it grows from, 0 when it has its size
    // current: its heart when that one stays, null to look for a new place
    // side: where its heart has always been, null for a new tree
    Shape(AethornBlocks blocks, IBlockAccessor world, BlockPos foot, int seed, int height, int from, HeartPlace? current, (int X, int Y, int Z)? side = null, bool isWild = false)
    {
        (this.blocks, this.world, this.foot, at, this.isWild) = (blocks, world, foot, foot.Copy(), isWild);
        var tree = new Skeleton(seed);
        var ground = Land.GroundUnder(world, foot);
        if (from > 0) old = CellsOf(new Wood(tree, from).On(ground, side));
        var whole = new Wood(tree, height).On(ground, side);
        logs = whole.Logs;
        var room = new Room(whole, new Leaves(whole), SiteAt);
        IsTight = current == null && room.IsTight;
        if (IsTight) return;

        var heart = current ?? room.Heart!;
        var hole = heart.Blocks.ToHashSet();
        if (current == null) Heart = [.. hole.OrderBy(part => part == heart.At).Select(part => Change(part, part == heart.At ? blocks.Heart(heart) : blocks.HeartPart))];
        var wanted = Wanted(room);
        Size = wanted.Count;
        if (from > 0 && current == null)
            Bark = [.. from log in room.Wood.Logs
                       where !hole.Contains(log)
                       from way in Enumerable.Range(0, BarkFace.Sides.Count)
                       let face = new BarkFace(log, way)
                       where !wanted.ContainsKey(face.Front) && SiteAt(face.Front) == Site.Free
                       select face];
        var steps = wanted.Where(cell => !hole.Contains(cell.Key) && SiteAt(cell.Key) == Site.Free).Select(cell => Change(cell.Key, cell.Value))
            .Concat(old.Where(cell => !hole.Contains(cell) && !wanted.ContainsKey(cell) && blocks.Owns(BlockAt(cell))).Select(cell => Change(cell, 0)))
            .Where(step => step.Was != step.Block)
            .ToLookup(step => current == null && IsLow(step, room.Wood, heart));
        Trunk = [.. steps[true]];
        Rest = [.. steps[false].OrderBy(step => Far(step.At) - (step.Block == blocks.Lit ? LightAhead : 0))];
    }

    public bool IsTight { get; }

    // the one that bears it last
    public IReadOnlyList<Step> Heart { get; } = [];

    public IReadOnlyList<Step> Trunk { get; } = [];

    public IReadOnlyList<Step> Rest { get; } = [];

    // where runes can come out, when it grows
    public IReadOnlyCollection<BarkFace> Bark { get; } = [];

    // in blocks, once whole
    public int Size { get; }

    public static Shape InTheWild(AethornBlocks blocks, IBlockAccessor land, BlockPos foot, int seed, int height) => new(blocks, land, foot, seed, height, 0, null, isWild: true);

    // takes a while, so away from the main thread and back
    public static void Find(ICoreAPI api, AethornBlocks blocks, BlockPos foot, int seed, int height, int from, HeartPlace? current, (int X, int Y, int Z)? side, System.Action<Shape> then)
    {
        var world = api.World.GetBlockAccessor(false, false, false);
        TyronThreadPool.QueueTask(() =>
        {
            var shape = new Shape(blocks, world, foot.Copy(), seed, height, from, current, side);
            api.Event.EnqueueMainThreadTask(() => then(shape), "sylvaren-shape");
        }, "sylvaren-shape");
    }

    static HashSet<(int X, int Y, int Z)> CellsOf(Wood wood) => [.. wood.Logs, .. wood.Twigs, .. new Leaves(wood).Blocks];

    Dictionary<(int X, int Y, int Z), int> Wanted(Room room)
    {
        var glow = new Glow(room.Wood, room.Leaves);
        var wanted = room.Wood.Logs.ToDictionary(log => log, log => blocks.Trunk(room.Wood.Logs, log));
        foreach (var twig in room.Wood.Twigs) wanted[twig] = blocks.Branchy;
        foreach (var leaf in room.Leaves.Blocks) wanted[leaf] = glow.Blocks.Contains(leaf) ? blocks.Lit : blocks.Plain;
        return wanted;
    }

    // what the old heart leaves behind goes with the trunk too
    bool IsLow(Step step, Wood wood, HeartPlace heart) =>
        wood.Logs.Contains(step.At) && step.At.Y <= heart.At.Y + AboveHeart || BlockAt(step.At) is BlockHeart;

    // its own old blocks give way to the new ones
    Site SiteAt((int X, int Y, int Z) cell)
    {
        var block = BlockAt(cell);
        // its trunk goes down to the bed
        if (Land.IsWater(block) && logs.Contains(cell)) return Site.Free;
        bool isCutting = cell == (0, 0, 0) && block.FirstCodePart() == "aethorncutting";
        bool isInTheWay = isWild && block.BlockMaterial == EnumBlockMaterial.Wood && Land.SiteOf(block) == Site.Natural;
        // under the tree it is the ground, higher up it may be an igloo
        if (Land.IsDeepSnow(block) && (isWild || cell.Y < 0)) return Site.Natural;
        return isCutting || isInTheWay || old.Contains(cell) && blocks.Owns(block) ? Site.Free : Land.SiteOf(block);
    }

    Step Change((int X, int Y, int Z) cell, int block) => new(cell, BlockAt(cell).Id, block);

    Block BlockAt((int X, int Y, int Z) cell) => world.GetBlock(at.Set(foot.X + cell.X, foot.Y + cell.Y, foot.Z + cell.Z));

    static double Far((int X, int Y, int Z) at) => System.Math.Sqrt(at.X * at.X + at.Y * at.Y + at.Z * at.Z);
}
