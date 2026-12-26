using System;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// a heart, or one of the blocks around it: they go together, whatever takes one
public class BlockHeart : Block
{
    internal static readonly string[] Sizes = ["small", "quad", "nine", "sixteen"];

    internal HeartPlace PlaceAt((int X, int Y, int Z) at)
    {
        var side = BlockFacing.FromCode(Variant["side"]).Normali;
        return new(at, (side.X, side.Y, side.Z), Array.IndexOf(Sizes, Variant["size"]) + 1);
    }

    public override void OnBlockRemoved(IWorldAccessor world, BlockPos pos)
    {
        var whole = world.Side == EnumAppSide.Server ? BlockEntityHeart.At(world, pos)?.Blocks.ToList() : null;
        base.OnBlockRemoved(world, pos);
        foreach (var part in whole ?? [])
            if (world.BlockAccessor.GetBlock(part) is BlockHeart) world.BlockAccessor.SetBlock(0, part);
    }
}
