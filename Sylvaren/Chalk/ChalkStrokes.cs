using Sylvaren.Core.Chalk;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Chalk;

public static class ChalkStrokes
{
    const double Reach = 7;

    public static void Apply(IServerPlayer player, ChalkStroke received)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (received.Face is < 0 or > 5 || received.Points is not { Count: >= 2 and <= ChalkStroke.MaxPoints } || received.Points.Count % 2 != 0) return;
        if (ChalkStick.Ink(slot) is not { } ink) return;
        var face = ChalkPlane.Facing(received);

        int marked = Mark(player, received, face, ink, received.RubOut ? ChalkStick.Eraser(slot) : 0);
        if (!received.RubOut && marked > 0 && player.WorldData.CurrentGameMode != EnumGameMode.Creative && slot.Itemstack is { } stick)
            stick.Collectible.DamageItem(player.Entity.World, player.Entity, slot, marked);

        if (!received.Done || received.RubOut || face != BlockFacing.DOWN || slot.Itemstack == null) return;
        var end = ChalkPlane.Cell(face, received.Depth, received.Points[^2] >> 4, received.Points[^1] >> 4);
        if (InReach(player, end)) ChalkCircle.TryAt(player, slot, received.Depth, (received.Points[^2], received.Points[^1]));
    }

    static int Mark(IServerPlayer player, ChalkStroke received, BlockFacing face, ChalkInk ink, int reach)
    {
        var world = player.Entity.World;
        int changed = 0;
        var touched = new HashSet<BlockEntityChalk>();
        var mayMark = new Dictionary<BlockPos, bool>();
        foreach (var (pos, fromU, fromV, toU, toV) in ChalkPlane.Segments(received, 0, reach))
        {
            if (!InReach(player, pos)) continue;
            if (!received.RubOut && !Scribble.Touches(fromU, fromV, toU, toV)) continue;
            if (!mayMark.TryGetValue(pos, out bool may)) mayMark[pos] = may = world.Claims.TryAccess(player, pos, EnumBlockAccessFlags.BuildOrBreak);
            if (!may || ChalkAt(world, pos, face, received.RubOut) is not { } chalk) continue;
            int marked = chalk.Mark(face, fromU, fromV, toU, toV, received.RubOut, reach, ink);
            if (marked > 0) touched.Add(chalk);
            changed += marked;
        }
        foreach (var chalk in touched)
            if (!chalk.IsEmpty)
            {
                chalk.MarkDirty(true);
                chalk.Relight();
            }
        return changed;
    }

    static bool InReach(IServerPlayer player, BlockPos pos) => player.Entity.Pos.DistanceTo(pos.ToVec3d().Add(0.5, 0.5, 0.5)) <= Reach;

    static BlockEntityChalk? ChalkAt(IWorldAccessor world, BlockPos pos, BlockFacing face, bool rubOut)
    {
        if (!world.BlockAccessor.GetBlock(pos.AddCopy(face)).SideSolid[face.Opposite.Index]) return null;
        if (world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos) is { } chalk) return chalk;
        if (rubOut || world.BlockAccessor.GetBlock(pos).Replaceable < 6000 || BlockChalk.Wet(world, pos) || world.GetBlock(new AssetLocation("sylvaren", "chalk")) is not { } block) return null;
        world.BlockAccessor.SetBlock(block.Id, pos);
        return world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos);
    }
}
