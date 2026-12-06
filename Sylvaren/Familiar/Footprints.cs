using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Footprints : IRenderer
{
    const int Max = 16;
    const float Life = 2.5f;
    const float Size = 0.16f;

    readonly ICoreClientAPI capi;
    readonly MeshRef quad;
    readonly LoadedTexture white;
    readonly Vec3d[] at = new Vec3d[Max];
    readonly BlockFacing?[] face = new BlockFacing?[Max];
    readonly long[] born = new long[Max];
    readonly Matrixf model = new();
    readonly Vec4f tint;
    int next;

    public double RenderOrder => 0.5;
    public int RenderRange => 32;

    public Footprints(ICoreClientAPI capi, int r, int g, int b)
    {
        this.capi = capi;
        quad = capi.Render.UploadMesh(QuadMeshUtil.GetCustomQuad(-0.5f, -0.5f, 0, 1, 1, 255, 255, 255, 255));
        white = new LoadedTexture(capi);
        capi.Render.LoadOrUpdateTextureFromRgba([-1], false, 0, ref white);
        tint = new Vec4f(r / 255f, g / 255f, b / 255f, 1);
        for (int i = 0; i < Max; i++) at[i] = new Vec3d();
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-footprints");
    }

    public void Add(double x, double y, double z, BlockFacing on)
    {
        at[next].Set(x, y, z);
        face[next] = on;
        born[next] = capi.World.ElapsedMilliseconds;
        next = (next + 1) % Max;
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        var render = capi.Render;
        var cam = capi.World.Player.Entity.CameraPos;
        long now = capi.World.ElapsedMilliseconds;
        IStandardShaderProgram? prog = null;
        for (int i = 0; i < Max; i++)
        {
            if (face[i] is not { } f) continue;
            float left = 1 - (now - born[i]) / 1000f / Life;
            if (left <= 0)
            {
                face[i] = null;
                continue;
            }
            if (prog == null)
            {
                render.GlDisableCullFace();
                render.GlToggleBlend(true);
                prog = render.PreparedStandardShader((int)at[i].X, (int)at[i].Y, (int)at[i].Z);
                prog.Tex2D = white.TextureId;
                prog.ViewMatrix = render.CameraMatrixOriginf;
                prog.ProjectionMatrix = render.CurrentProjectionMatrix;
                prog.NormalShaded = 0;
                prog.ExtraGlow = 255;
                prog.ExtraGodray = 0;
                prog.SsaoAttn = 0;
                prog.OverlayOpacity = 0;
                prog.AlphaTest = 0.01f;
            }
            tint.A = left;
            prog.RgbaTint = tint;
            model.Identity().Translate(at[i].X - cam.X, at[i].Y - cam.Y, at[i].Z - cam.Z);
            if (f.Axis == EnumAxis.Y) model.RotateXDeg(90);
            else if (f.Axis == EnumAxis.X) model.RotateYDeg(90);
            float size = Size * (0.6f + 0.4f * left);
            model.Scale(size, size, size);
            prog.ModelMatrix = model.Values;
            render.RenderMesh(quad);
        }
        if (prog == null) return;
        prog.Stop();
        render.GlEnableCullFace();
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        quad.Dispose();
        white.Dispose();
    }
}
