using System;
using System.Collections.Generic;
using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

// u, v: x/z on floors and ceilings, x/y on north and south walls, z/y on east and west
public static class ChalkPlane
{
    public static (int Face, int Depth, int U, int V)? At(IWorldAccessor world, BlockSelection? blockSel)
    {
        if (blockSel == null || !world.BlockAccessor.GetBlock(blockSel.Position).SideSolid[blockSel.Face.Index]) return null;
        var cell = blockSel.Position.AddCopy(blockSel.Face);
        if (world.BlockAccessor.GetBlock(cell).Replaceable < 6000 || BlockChalk.Wet(world, cell)) return null;
        var face = blockSel.Face.Opposite;
        var (u, v) = InPlane(face, blockSel.Position.ToVec3d().Add(blockSel.HitPosition));
        return (face.Index, Depth(face, cell), u, v);
    }

    public static BlockFacing Facing(ChalkStroke line) => BlockFacing.ALLFACES[line.Face];

    public static IEnumerable<(BlockPos Pos, int FromU, int FromV, int ToU, int ToV)> Segments(ChalkStroke line, int start, int reach)
    {
        var points = line.Points;
        var face = Facing(line);
        for (int i = start; i < points.Count; i += 2)
        {
            int fromU = points[Math.Max(i - 2, 0)], fromV = points[Math.Max(i - 1, 1)], toU = points[i], toV = points[i + 1];
            if (Math.Abs((long)toU - fromU) > Scribble.Size || Math.Abs((long)toV - fromV) > Scribble.Size) yield break;
            for (int cu = (Math.Min(fromU, toU) - reach) >> 4; cu <= (Math.Max(fromU, toU) + reach) >> 4; cu++)
                for (int cv = (Math.Min(fromV, toV) - reach) >> 4; cv <= (Math.Max(fromV, toV) + reach) >> 4; cv++)
                    yield return (Cell(face, line.Depth, cu, cv), fromU - cu * 16, fromV - cv * 16, toU - cu * 16, toV - cv * 16);
        }
    }

    public static BlockPos Cell(BlockFacing face, int depth, int cu, int cv) => face.Axis switch
    {
        EnumAxis.Y => new BlockPos(cu, depth, cv),
        EnumAxis.Z => new BlockPos(cu, cv, depth),
        _ => new BlockPos(depth, cv, cu),
    };

    static (int U, int V) InPlane(BlockFacing face, Vec3d at) => face.Axis switch
    {
        EnumAxis.Y => (Voxel(at.X), Voxel(at.Z)),
        EnumAxis.Z => (Voxel(at.X), Voxel(at.Y)),
        _ => (Voxel(at.Z), Voxel(at.Y)),
    };

    static int Voxel(double coordinate) => (int)Math.Floor(coordinate * 16);

    static int Depth(BlockFacing face, BlockPos cell) => face.Axis switch
    {
        EnumAxis.Y => cell.Y,
        EnumAxis.Z => cell.Z,
        _ => cell.X,
    };
}
