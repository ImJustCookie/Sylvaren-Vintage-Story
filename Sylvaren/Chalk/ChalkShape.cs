using System.Collections.Generic;
using Sylvaren.Core.Chalk;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public static class ChalkShape
{
    const double Lift = 0.05, Rocky = 0.35;

    public static Shape Of(Scribble?[] faces, BlockPos pos)
    {
        var elements = new List<ShapeElement>();
        foreach (var face in BlockFacing.ALLFACES)
            if (faces[face.Index] is { } scribble)
                foreach (var (u, v) in scribble.Marks())
                {
                    double roll = Roll(pos, face, u, v);
                    if (roll >= Ink.Noise / 2) elements.Add(Voxel(face, u, v, roll < Rocky ? "rock" : "chalk"));
                }
        return new Shape { Elements = [.. elements] };
    }

    static double Roll(BlockPos pos, BlockFacing face, int u, int v) =>
        Ink.PixelHash(u + 16 * Hand.Seed(pos.X, pos.Y, pos.Z), v + 16 * face.Index);

    static ShapeElement Voxel(BlockFacing face, int u, int v, string texture)
    {
        var (from, to) = Bounds(face, u, v);
        var faces = new ShapeElementFace[6];
        faces[face.Opposite.Index] = new ShapeElementFace { Texture = texture, Uv = [u, v, u + 1, v + 1] };
        return new ShapeElement { Name = $"{face.Code}-{u}-{v}", From = from, To = to, FacesResolved = faces };
    }

    static (double[] From, double[] To) Bounds(BlockFacing face, int u, int v) => face.Index switch
    {
        BlockFacing.indexDOWN => ([u, 0, v], [u + 1, Lift, v + 1]),
        BlockFacing.indexUP => ([u, 16 - Lift, v], [u + 1, 16, v + 1]),
        BlockFacing.indexNORTH => ([u, v, 0], [u + 1, v + 1, Lift]),
        BlockFacing.indexSOUTH => ([u, v, 16 - Lift], [u + 1, v + 1, 16]),
        BlockFacing.indexWEST => ([0, v, u], [Lift, v + 1, u + 1]),
        _ => ([16 - Lift, v, u], [16, v + 1, u + 1]),
    };
}
