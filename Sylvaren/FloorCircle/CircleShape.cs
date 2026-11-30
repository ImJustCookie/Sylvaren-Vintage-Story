using System.Collections.Generic;
using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public static class CircleShape
{
    const double ChalkHeight = 0.5;
    static readonly float[] whole = [0, 0, 16, 16];

    public static Shape Of(Circle circle, byte[]? relief)
    {
        var voxels = new List<ShapeElement>();
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
            {
                if (circle.IsClosed)
                {
                    byte alpha = relief?[x * Layout.Size + z] ?? 0;
                    if (alpha > 0) voxels.Add(Voxel(x, z, ChalkHeight * alpha / 255, "circle", [x / 3f, z / 3f, (x + 1) / 3f, (z + 1) / 3f]));
                }
                else if (circle.HasChalk(x, z)) voxels.Add(Voxel(x, z, ChalkHeight, "chalk", whole));
            }
        return new Shape { Elements = [.. voxels] };
    }

    // the circle's block is the middle of the 3x3, so the grid starts one block back
    static ShapeElement Voxel(int x, int z, double height, string texture, float[] uv)
    {
        var faces = new ShapeElementFace[6];
        foreach (var facing in new[] { BlockFacing.UP, BlockFacing.NORTH, BlockFacing.EAST, BlockFacing.SOUTH, BlockFacing.WEST })
            faces[facing.Index] = new ShapeElementFace { Texture = texture, Uv = uv };
        return new ShapeElement { Name = $"{x}-{z}", From = [x - 16, 0, z - 16], To = [x - 15, height, z - 15], FacesResolved = faces };
    }
}
