using System.Collections.Generic;
using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public static class CircleShape
{
    const double ChalkHeight = 0.5;
    static readonly BlockFacing[] sides = [BlockFacing.NORTH, BlockFacing.EAST, BlockFacing.SOUTH, BlockFacing.WEST];

    public static Shape Of(Circle circle, byte[]? relief)
    {
        var heights = new double[Layout.Size, Layout.Size];
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
                heights[x, z] = circle.IsClosed ? ChalkHeight * (relief?[x * Layout.Size + z] ?? 0) / 255
                    : circle.HasChalk(x, z) ? ChalkHeight : 0;

        var voxels = new List<ShapeElement>();
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
            {
                if (heights[x, z] <= 0) continue;
                float[] uv = circle.IsClosed ? [x / 3f, z / 3f, (x + 1) / 3f, (z + 1) / 3f] : [x % 16, z % 16, x % 16 + 1, z % 16 + 1];
                voxels.Add(Voxel(x, z, heights, circle.IsClosed ? "circle" : "chalk", uv));
            }
        return new Shape { Elements = [.. voxels] };
    }

    // the circle's block is the middle of the 3x3, so the grid starts one block back
    static ShapeElement Voxel(int x, int z, double[,] heights, string texture, float[] uv)
    {
        double height = heights[x, z];
        var faces = new ShapeElementFace[6];
        faces[BlockFacing.UP.Index] = new ShapeElementFace { Texture = texture, Uv = uv };
        foreach (var side in sides)
        {
            int nx = x + side.Normali.X, nz = z + side.Normali.Z;
            bool inside = nx >= 0 && nz >= 0 && nx < Layout.Size && nz < Layout.Size;
            if (!inside || heights[nx, nz] < height) faces[side.Index] = new ShapeElementFace { Texture = texture, Uv = uv };
        }
        return new ShapeElement { Name = $"{x}-{z}", From = [x - 16, 0, z - 16], To = [x - 15, height, z - 15], FacesResolved = faces };
    }
}
