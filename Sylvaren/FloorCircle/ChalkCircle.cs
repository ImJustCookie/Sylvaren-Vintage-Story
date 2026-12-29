using System.Collections.Generic;
using System.Linq;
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
        var middle = new BlockPos(end.X >> 4, y, end.Z >> 4);
        var floor = new Dictionary<(int X, int Z), ChalkInk>();
        foreach (var chalk in ChalkAround(world, middle, Around))
            if (chalk.On(BlockFacing.DOWN) is { } scribble)
                foreach (var (u, v) in scribble.Marks()) floor[(chalk.Pos.X * 16 + u, chalk.Pos.Z * 16 + v)] = scribble.InkAt(u, v);
        var joined = CircleFit.JoinedTo(end, floor.Keys.ToHashSet());
        if (joined.Count is < CircleFit.Sectors or > CircleFit.MostMarks) return;
        // only temporal chalk makes the ring, plain chalk on it is a stray
        var ring = joined.Where(m => floor[m].Magic).ToList();
        int strays = joined.Count - ring.Count;
        var others = floor.Keys.Except(joined).ToList();

        var (verdict, cx, cz) = CircleFit.Read(ring, others, strays);
        int? tilt = null;
        if (verdict == RingVerdict.NotARing && SigilFit.Read(ring, others, strays) is { Verdict: not RingVerdict.NotARing } sigil)
            (verdict, cx, cz, tilt) = sigil;
        if (verdict == RingVerdict.NotARing)
        {
            if (strays > 0 && (CircleFit.Read(joined, others).Verdict != RingVerdict.NotARing || SigilFit.Read(joined, others).Verdict != RingVerdict.NotARing))
                Tell(player, "circle-plainpart");
            return;
        }
        if (verdict != RingVerdict.Fits)
        {
            Tell(player, "circle-" + verdict.ToString().ToLowerInvariant());
            return;
        }

        var at = new BlockSelection { Position = new BlockPos(cx, y, cz), Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0, 0.5) };
        if (!OnFlatGround(world, at.Position))
        {
            Tell(player, "circle-uneven");
            return;
        }
        if (world.GetBlock(new AssetLocation("sylvaren", "circle")) is not { } circle) return;
        string failure = "";
        if (!circle.CanPlaceBlock(world, player, at, ref failure))
        {
            player.SendIngameError(failure, Lang.GetL(player.LanguageCode, "placefailure-" + failure));
            return;
        }
        RubOut(world, y, joined);
        if (!circle.TryPlaceBlock(world, player, slot.Itemstack, at, ref failure) || world.BlockAccessor.GetBlockEntity<BlockEntityCircle>(at.Position) is not { } placed) return;
        placed.Circle.BorderInk = ChalkInk.MostUsed(ring.Select(m => floor[m]), ink);
        if (tilt is int turned)
        {
            placed.Circle.Choose(Circle.Meditation, [], 0, player.PlayerUID);
            placed.Circle.Tilt = turned;
        }
        placed.MarkDirty(true);
        placed.Relight();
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
