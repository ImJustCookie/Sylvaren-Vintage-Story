using System.Collections.Generic;
using Sylvaren.Chalk;
using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public static class ChalkCircle
{
    // a ring is at most two blocks from its centre, and the stroke ended somewhere on it
    const int Around = 4;

    public static void TryAt(IServerPlayer player, ItemSlot slot, BlockPos space)
    {
        var world = player.Entity.World;
        var marks = new List<(int X, int Z)>();
        foreach (var chalk in ChalkAround(world, space, Around))
            foreach (var (u, v) in chalk.On(BlockFacing.DOWN)?.Marks() ?? [])
                marks.Add((chalk.Pos.X * 16 + u, chalk.Pos.Z * 16 + v));
        if (CircleFit.Centre(marks) is not { } centre) return;

        var at = new BlockSelection { Position = new BlockPos(centre.X, space.Y, centre.Z), Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0, 0.5) };
        if (!OnFlatGround(world, at.Position))
        {
            player.SendIngameError("uneven", Lang.GetL(player.LanguageCode, "sylvaren:circle-uneven"));
            return;
        }
        if (world.GetBlock(new AssetLocation("sylvaren", "circle")) is not { } circle) return;
        string failure = "";
        if (!circle.CanPlaceBlock(world, player, at, ref failure))
        {
            player.SendIngameError(failure, Lang.GetL(player.LanguageCode, "placefailure-" + failure));
            return;
        }
        foreach (var chalk in ChalkAround(world, at.Position, 2)) chalk.RubOff(BlockFacing.DOWN);
        circle.TryPlaceBlock(world, player, slot.Itemstack, at, ref failure);
    }

    static List<BlockEntityChalk> ChalkAround(IWorldAccessor world, BlockPos middle, int reach)
    {
        var found = new List<BlockEntityChalk>();
        for (int dx = -reach; dx <= reach; dx++)
            for (int dz = -reach; dz <= reach; dz++)
                if (world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(middle.AddCopy(dx, 0, dz)) is { } chalk) found.Add(chalk);
        return found;
    }

    static bool OnFlatGround(IWorldAccessor world, BlockPos centre)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (!world.BlockAccessor.GetBlock(centre.AddCopy(dx, -1, dz)).SideSolid[BlockFacing.UP.Index]) return false;
        return true;
    }
}
