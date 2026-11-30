using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public static class CircleShape
{
    const double Lift = 0.1;

    // the circle's block is the middle of the 3x3, so the drawing starts one block back
    public static Shape Drawing()
    {
        var faces = new ShapeElementFace[6];
        faces[BlockFacing.UP.Index] = new ShapeElementFace { Texture = "circle", Uv = [0, 0, 16, 16] };
        return new Shape { Elements = [new ShapeElement { Name = "drawing", From = [-16, 0, -16], To = [32, Lift, 32], FacesResolved = faces }] };
    }
}
