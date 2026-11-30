using System.Collections.Generic;
using Sylvaren.Core.Circles;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public static class CircleShape
{
    const double Lift = 0.1, InkLift = 0.15;

    public static Shape Of(Circle circle)
    {
        var elements = new List<ShapeElement> { Flat("drawing", -16, -16, 32, 32, Lift, "circle", [0, 0, 16, 16]) };
        foreach (var (x, z) in CircleInk.Voxels(circle))
            elements.Add(Flat($"{x}-{z}", x - 16, z - 16, x - 15, z - 15, InkLift, "chalk", [x % 16, z % 16, x % 16 + 1, z % 16 + 1]));
        return new Shape { Elements = [.. elements] };
    }

    static ShapeElement Flat(string name, double x1, double z1, double x2, double z2, double height, string texture, float[] uv)
    {
        var faces = new ShapeElementFace[6];
        faces[BlockFacing.UP.Index] = new ShapeElementFace { Texture = texture, Uv = uv };
        return new ShapeElement { Name = name, From = [x1, 0, z1], To = [x2, height, z2], FacesResolved = faces };
    }
}
