using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Chalk;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public static class ChalkShape
{
    const double Lift = 0.05;

    public static Shape Of(Scribble?[] faces, BlockPos pos)
    {
        var elements = new List<ShapeElement>();
        foreach (var face in BlockFacing.ALLFACES)
        {
            if (faces[face.Index] is not { } scribble) continue;
            foreach (var (u, v) in scribble.Marks().Concat(scribble.Bleed(Seed(pos, face)))) elements.Add(Voxel(face, u, v));
        }
        return new Shape { Elements = [.. elements] };
    }

    public static Cuboidf Box(BlockFacing face)
    {
        var (from, to) = Bounds(face, 0, 0, Scribble.Size, Scribble.Size, 1);
        return new Cuboidf((float)from[0] / 16, (float)from[1] / 16, (float)from[2] / 16, (float)to[0] / 16, (float)to[1] / 16, (float)to[2] / 16);
    }

    static ShapeElement Voxel(BlockFacing face, int u, int v)
    {
        var (from, to) = Bounds(face, u, v, u + 1, v + 1, Lift);
        var faces = new ShapeElementFace[6];
        faces[face.Opposite.Index] = new ShapeElementFace { Texture = "chalk", Uv = [u, v, u + 1, v + 1] };
        return new ShapeElement { Name = $"{face.Code}-{u}-{v}", From = from, To = to, FacesResolved = faces };
    }

    static (double[] From, double[] To) Bounds(BlockFacing face, int u0, int v0, int u1, int v1, double depth) => face.Index switch
    {
        BlockFacing.indexDOWN => ([u0, 0, v0], [u1, depth, v1]),
        BlockFacing.indexUP => ([u0, 16 - depth, v0], [u1, 16, v1]),
        BlockFacing.indexNORTH => ([u0, v0, 0], [u1, v1, depth]),
        BlockFacing.indexSOUTH => ([u0, v0, 16 - depth], [u1, v1, 16]),
        BlockFacing.indexWEST => ([0, v0, u0], [depth, v1, u1]),
        _ => ([16 - depth, v0, u0], [16, v1, u1]),
    };

    static int Seed(BlockPos pos, BlockFacing face) => pos.X * 73856093 ^ pos.Y * 19349663 ^ pos.Z * 83492791 ^ face.Index;
}
