using System;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// a heart, or one of the blocks around it: they go together, whatever takes one
public class BlockHeart : Block
{
    const int ChopEvery = 12;

    internal static readonly string[] Sizes = ["small", "quad", "nine", "sixteen"];

    internal HeartPlace PlaceAt((int X, int Y, int Z) at)
    {
        var side = BlockFacing.FromCode(Variant["side"]).Normali;
        return new(at, (side.X, side.Y, side.Z), Array.IndexOf(Sizes, Variant["size"]) + 1);
    }

    // slow and loud
    public override float OnGettingBroken(IPlayer player, BlockSelection blockSel, ItemSlot itemslot, float remainingResistance, float dt, int counter)
    {
        if (counter % ChopEvery == 0) api.World.PlaySoundAt(new AssetLocation($"game:sounds/block/chop{1 + counter / ChopEvery % 3}"), blockSel.Position.X + 0.5, blockSel.Position.Y + 0.5, blockSel.Position.Z + 0.5, null, true, 48);
        return base.OnGettingBroken(player, blockSel, itemslot, remainingResistance, dt, counter);
    }

    public override void OnBlockRemoved(IWorldAccessor world, BlockPos pos)
    {
        var whole = world.Side == EnumAppSide.Server ? BlockEntityHeart.At(world, pos)?.Blocks.ToList() : null;
        base.OnBlockRemoved(world, pos);
        foreach (var part in whole ?? [])
            if (world.BlockAccessor.GetBlock(part) is BlockHeart) world.BlockAccessor.SetBlock(0, part);
    }
}
