using System.Collections.Generic;
using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public static class CircleShape
{
    const double ChalkHeight = 0.5;
    const double DrawingHeight = 0.1;

    // the circle's block is the middle of the 3x3, so the grid starts one block back
    public static Shape Of(Circle circle)
    {
        if (circle.IsClosed)
        {
            var faces = new ShapeElementFace[6];
            faces[BlockFacing.UP.Index] = new ShapeElementFace { Texture = "circle", Uv = [0, 0, 16, 16] };
            return new Shape { Elements = [new ShapeElement { Name = "drawing", From = [-16, 0, -16], To = [32, DrawingHeight, 32], FacesResolved = faces }] };
        }

        var voxels = new List<ShapeElement>();
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
                if (circle.HasChalk(x, z)) voxels.Add(Voxel(x, z));
        return new Shape { Elements = [.. voxels] };
    }

    static ShapeElement Voxel(int x, int z)
    {
        var faces = new ShapeElementFace[6];
        foreach (var facing in new[] { BlockFacing.UP, BlockFacing.NORTH, BlockFacing.EAST, BlockFacing.SOUTH, BlockFacing.WEST })
            faces[facing.Index] = new ShapeElementFace { Texture = "chalk", Uv = [x % 16, z % 16, x % 16 + 1, z % 16 + 1] };
        return new ShapeElement { Name = $"{x}-{z}", From = [x - 16, 0, z - 16], To = [x - 15, ChalkHeight, z - 15], FacesResolved = faces };
    }
}
