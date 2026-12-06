using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Sylvaren.Familiar;

public class FamiliarRenderer(Entity entity, ICoreClientAPI api) : EntityShapeRenderer(entity, api)
{
    readonly float[] shift = Mat4f.Create();

    public override void DoRender3DOpaque(float dt, bool isShadowPass)
    {
        base.DoRender3DOpaque(dt, isShadowPass);
        if (entity.ClimbingOnFace is not { } wall) return;
        var n = wall.Normald;
        double pos = wall.Axis == EnumAxis.X ? entity.Pos.X : entity.Pos.Z;
        double toward = wall.Axis == EnumAxis.X ? n.X : n.Z;
        // vanilla pivots at half box height, belly ends short of the wall
        double gap = (Math.Round(pos + toward * 0.3) - pos) * toward - entity.SelectionBox.Y2 / 2;
        float by = (float)GameMath.Clamp(gap, 0, 0.2);
        Mat4f.Identity(shift);
        Mat4f.Translate(shift, shift, (float)n.X * by, 0, (float)n.Z * by);
        Mat4f.Mul(ModelMat, shift, ModelMat);
    }
}
