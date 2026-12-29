using Sylvaren.Chalk;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public static class ChalkCircle
{
    const int Around = 4;

    public static void TryAt(IServerPlayer player, ItemSlot slot, int y, (int X, int Z) end)
    {
        if (ChalkStick.Ink(slot) is not { Magic: true } ink) return;
        var world = player.Entity.World;
        var floor = MarksAround(world, new BlockPos(end.X >> 4, y, end.Z >> 4));
        var joined = CircleFit.JoinedTo(end, floor.Keys.ToHashSet());
        if (joined.Count is < CircleFit.Sectors or > CircleFit.MostMarks) return;
        var others = floor.Keys.Except(joined).ToList();
        var ring = joined.Where(mark => floor[mark].Magic).ToList();
        int strays = joined.Count - ring.Count;

        var (verdict, x, z, tilt) = Read(ring, others, strays);
        if (verdict != RingVerdict.Fits)
        {
            if (verdict != RingVerdict.NotARing) Tell(player, "circle-" + verdict.ToString().ToLowerInvariant());
            else if (strays > 0 && Read(joined, others, 0).Verdict != RingVerdict.NotARing) Tell(player, "circle-plainpart");
            return;
        }
        var centre = new BlockPos(x, y, z);
        if (CirclePlacedAt(player, slot, centre, () => RubOut(world, y, joined)) is not { } placed) return;
        placed.Circle.BorderInk = ChalkInk.MostUsedOr(ring.Select(mark => floor[mark]), ink);
        if (tilt is int turned)
        {
            placed.Circle.Choose(Circle.MeditationSigil, [], 0, player.PlayerUID);
            placed.Circle.SigilTilt = turned;
        }
        placed.MarkDirty(true);
        placed.Relight();
    }

    static Dictionary<(int X, int Z), ChalkInk> MarksAround(IWorldAccessor world, BlockPos middle)
    {
        var floor = new Dictionary<(int X, int Z), ChalkInk>();
        for (int dx = -Around; dx <= Around; dx++)
            for (int dz = -Around; dz <= Around; dz++)
            {
                if (world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(middle.AddCopy(dx, 0, dz)) is not { } chalk || chalk.On(BlockFacing.DOWN) is not { } scribble) continue;
                foreach (var (u, v) in scribble.Marks()) floor[(chalk.Pos.X * 16 + u, chalk.Pos.Z * 16 + v)] = scribble.InkAt(u, v);
            }
        return floor;
    }

    static (RingVerdict Verdict, int X, int Z, int? Tilt) Read(List<(int X, int Z)> marks, List<(int X, int Z)> others, int strays)
    {
        var (verdict, x, z) = CircleFit.Read(marks, others, strays);
        return verdict == RingVerdict.NotARing ? SigilFit.Read(marks, others, strays) : (verdict, x, z, null);
    }

    static BlockEntityCircle? CirclePlacedAt(IServerPlayer player, ItemSlot slot, BlockPos centre, Action makeRoom)
    {
        var world = player.Entity.World;
        if (!OnFlatGround(world, centre))
        {
            Tell(player, "circle-uneven");
            return null;
        }
        if (world.GetBlock(new AssetLocation("sylvaren", "circle")) is not { } circle) return null;
        var at = new BlockSelection { Position = centre, Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0, 0.5) };
        string failure = "";
        if (!circle.CanPlaceBlock(world, player, at, ref failure))
        {
            player.SendIngameError(failure, Lang.GetL(player.LanguageCode, "placefailure-" + failure));
            return null;
        }
        makeRoom();
        return circle.TryPlaceBlock(world, player, slot.Itemstack, at, ref failure) ? world.BlockAccessor.GetBlockEntity<BlockEntityCircle>(centre) : null;
    }

    static void Tell(IServerPlayer player, string key) =>
        player.SendIngameError(key, Lang.GetL(player.LanguageCode, "sylvaren:" + key));

    static void RubOut(IWorldAccessor world, int y, List<(int X, int Z)> ring)
    {
        foreach (var block in ring.GroupBy(m => (m.X >> 4, m.Z >> 4)))
        {
            if (world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(new BlockPos(block.Key.Item1, y, block.Key.Item2)) is not { } chalk) continue;
            foreach (var (x, z) in block) chalk.Mark(BlockFacing.DOWN, x & 15, z & 15, x & 15, z & 15, true, 0);
            if (!chalk.IsEmpty)
            {
                chalk.MarkDirty(true);
                chalk.Relight();
            }
        }
    }

    static bool OnFlatGround(IWorldAccessor world, BlockPos centre)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (!world.BlockAccessor.GetBlock(centre.AddCopy(dx, -1, dz)).SideSolid[BlockFacing.UP.Index]) return false;
        return true;
    }
}
