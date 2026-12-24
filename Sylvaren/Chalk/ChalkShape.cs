using System.Collections.Generic;
using Sylvaren.Core.Chalk;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Chalk;

public static class ChalkShape
{
    const double Lift = 0.05;
    const int Glow = 120;
    // how much darker a grain of chalk may be
    const double PlainGrain = 0.10, MagicGrain = 0.05;

    public static Shape Of(Scribble?[] faces, BlockPos pos)
    {
        var elements = new List<ShapeElement>();
        foreach (var face in BlockFacing.ALLFACES)
            if (faces[face.Index] is { } scribble)
                foreach (var (u, v) in scribble.Marks())
                {
                    double roll = Roll(pos, face, u, v);
                    if (roll < Ink.Noise / 2) continue;
                    var ink = scribble.InkAt(u, v);
                    elements.Add(Voxel(face, u, v, "chalk-" + ink.ColourCode, ink.Magic ? Glow : 0));
                }
        return new Shape { Elements = [.. elements] };
    }

    // one quad per voxel; glowing quads are temporal chalk
    public static void Grain(MeshData mesh, BlockPos pos)
    {
        int seed = Hand.Seed(pos.X, pos.Y, pos.Z);
        for (int quad = 0; quad < mesh.VerticesCount / 4; quad++)
        {
            int first = quad * 4;
            float x = 0, y = 0, z = 0;
            for (int i = first; i < first + 4; i++) (x, y, z) = (x + mesh.xyz[i * 3], y + mesh.xyz[i * 3 + 1], z + mesh.xyz[i * 3 + 2]);
            int vx = (int)(x * 4), vy = (int)(y * 4), vz = (int)(z * 4);
            double grain = (mesh.Flags[first] & 0xff) > 0 ? MagicGrain : PlainGrain;
            float by = (float)(1 - grain * Ink.PixelHash(vx + 37 * vz + 16 * seed, vy + 131));
            for (int i = first * 4; i < (first + 4) * 4; i++)
                if (i % 4 != 3) mesh.Rgba[i] = (byte)(mesh.Rgba[i] * by);
        }
    }

    static double Roll(BlockPos pos, BlockFacing face, int u, int v) =>
        Ink.PixelHash(u + 16 * Hand.Seed(pos.X, pos.Y, pos.Z), v + 16 * face.Index);

    static ShapeElement Voxel(BlockFacing face, int u, int v, string texture, int glow)
    {
        var (from, to) = Bounds(face, u, v);
        var faces = new ShapeElementFace[6];
        faces[face.Opposite.Index] = new ShapeElementFace { Texture = texture, Uv = [u, v, u + 1, v + 1], Glow = glow };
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
