using Vintagestory.API.Client;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Sylvaren.Familiar;

public class FamiliarRenderer : EntityShapeRenderer
{
    const float Length = 0.82f;
    const float Width = 0.38f;
    const float Thick = 0.2f;

    readonly float[] shift = Mat4f.Create();
    readonly Cuboidf floor;
    readonly Cuboidf onWall = new();
    Skin? skin;

    public FamiliarRenderer(Entity entity, ICoreClientAPI api) : base(entity, api)
    {
        floor = entity.SelectionBox.Clone();
    }

    public override TextureAtlasPosition this[string textureCode] => (skin ??= new(capi, entity.Properties.Client.Textures, Summon.ColourOn(entity)))[textureCode];

    public override void DoRender3DOpaque(float dt, bool isShadowPass)
    {
        if (entity.ClimbingOnFace is not { } wall)
        {
            entity.SelectionBox = floor;
            base.DoRender3DOpaque(dt, isShadowPass);
            return;
        }
        bool alongX = wall.Axis == EnumAxis.X;
        var n = wall.Normalf;
        float toward = alongX ? n.X : n.Z;
        double pos = alongX ? entity.Pos.X : entity.Pos.Z;
        float dist = (float)((Math.Round(pos + toward * 0.3) - pos) * toward);

        // boxes never turn, so on a wall it gets a tall thin one against the wall
        float near = toward * dist, far = toward * (dist - Thick);
        float a = Math.Min(near, far), b = Math.Max(near, far), w = Width / 2;
        if (alongX) onWall.Set(a, 0, -w, b, Length, w);
        else onWall.Set(-w, 0, a, w, Length, b);
        entity.SelectionBox = onWall;
        base.DoRender3DOpaque(dt, isShadowPass);

        // vanilla turns the model around half the box height
        float by = GameMath.Clamp(dist - onWall.Y2 / 2, -0.5f, 0.5f);
        Mat4f.Identity(shift);
        Mat4f.Translate(shift, shift, n.X * by, 0, n.Z * by);
        Mat4f.Mul(ModelMat, shift, ModelMat);
    }
}
