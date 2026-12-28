using System;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// the low trunk and the heart come at once, the heart sees to the rest
static class Planting
{
    public static void Plant(ICoreServerAPI api, int seed, int height, string color, BlockPos foot, Action onTooTight) =>
        Shape.Find(api, new AethornBlocks(api.World, color), foot, seed, height, 0, null, null, shape =>
        {
            if (shape.IsTight || !IsStillFree(api.World, foot, shape)) onTooTight();
            else SetTrunk(api.World, foot, shape).Begin(seed, height, foot, shape);
        });

    // nobody built where the heart goes since it was looked for, nor took the cutting away
    public static bool IsStillFree(IWorldAccessor world, BlockPos foot, Shape shape) =>
        shape.Heart.Concat(shape.Trunk.Where(step => step.At == (0, 0, 0))).All(part => world.BlockAccessor.GetBlock(foot.AddCopy(part.At.X, part.At.Y, part.At.Z)).Id == part.Was);

    public static bool IsSomeoneIn(IWorldAccessor world, BlockPos foot, Shape shape) =>
        world.AllOnlinePlayers.Any(player => player.Entity is { } entity && shape.Trunk.Concat(shape.Heart).Any(step =>
            Math.Abs(entity.Pos.X - foot.X - step.At.X - 0.5) < 0.85 && Math.Abs(entity.Pos.Z - foot.Z - step.At.Z - 0.5) < 0.85
            && entity.Pos.Y < foot.Y + step.At.Y + 1 && entity.Pos.Y + 1.9 > foot.Y + step.At.Y));

    public static BlockEntityHeart SetTrunk(IWorldAccessor world, BlockPos foot, Shape shape)
    {
        foreach (var step in shape.Trunk) Take(world, foot, step);
        world.BulkBlockAccessor.Commit();
        BlockPos at = foot;
        foreach (var part in shape.Heart) world.BlockAccessor.SetBlock(part.Block, at = foot.AddCopy(part.At.X, part.At.Y, part.At.Z));
        return (BlockEntityHeart)world.BlockAccessor.GetBlockEntity(at);
    }

    // the caller commits
    public static void Take(IWorldAccessor world, BlockPos foot, Step step)
    {
        var at = foot.AddCopy(step.At.X, step.At.Y, step.At.Z);
        var was = world.GetBlock(step.Was);
        int now = world.BlockAccessor.GetBlock(at).Id;
        // the old heart is gone by now
        if (now != step.Was && !(now == 0 && was is BlockHeart)) return;
        // in bulk, its light never reaches the players
        bool shines = was.LightHsv[2] > 0 || world.GetBlock(step.Block).LightHsv[2] > 0;
        (shines ? world.BlockAccessor : world.BulkBlockAccessor).SetBlock(step.Block, at);
    }
}
