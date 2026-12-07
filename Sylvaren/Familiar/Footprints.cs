using System;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Footprints : IRenderer
{
    const int Max = 48;
    const float Life = 6f;
    const float Cooling = 0.3f;
    const float Fading = 0.25f;
    const float Size = 0.1f;

    readonly ICoreClientAPI capi;
    readonly MeshRef quad;
    readonly LoadedTexture white;
    readonly Vec3d[] at = new Vec3d[Max];
    readonly Vec3d[] along = new Vec3d[Max];
    readonly Vec3d[] across = new Vec3d[Max];
    readonly Vec3d[] up = new Vec3d[Max];
    readonly long[] born = new long[Max];
    readonly bool[] alive = new bool[Max];
    readonly float[] model = new float[16];
    readonly Vec4f hot;
    readonly Vec4f cold;
    readonly float opacity;
    readonly Vec4f tint = new();
    readonly Vec4f lit = new(1, 1, 1, 1);
    int next;

    public double RenderOrder => 0.5;
    public int RenderRange => 32;

    public Footprints(ICoreClientAPI capi, int[] hot, int[] cold, float opacity)
    {
        this.capi = capi;
        // 2x2 with the top right cell left open
        var foot = QuadMeshUtil.GetCustomQuad(-0.5f, 0, 0, 0.5f, 0.5f, 255, 255, 255, 255);
        foot.AddMeshData(QuadMeshUtil.GetCustomQuad(-0.5f, -0.5f, 0, 0.5f, 0.5f, 255, 255, 255, 255));
        foot.AddMeshData(QuadMeshUtil.GetCustomQuad(0, -0.5f, 0, 0.5f, 0.5f, 255, 255, 255, 255));
        quad = capi.Render.UploadMesh(foot);
        white = new LoadedTexture(capi, 0, 1, 1);
        capi.Render.LoadOrUpdateTextureFromRgba([-1], false, 0, ref white);
        this.hot = new Vec4f(hot[0] / 255f, hot[1] / 255f, hot[2] / 255f, 1);
        this.cold = new Vec4f(cold[0] / 255f, cold[1] / 255f, cold[2] / 255f, 1);
        this.opacity = opacity;
        for (int i = 0; i < Max; i++)
        {
            at[i] = new Vec3d();
            along[i] = new Vec3d();
            across[i] = new Vec3d();
            up[i] = new Vec3d();
        }
        model[15] = 1;
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-footprints");
    }

    public void Add(Vec3d pos, Vec3d heading, Vec3d normal, bool mirrored)
    {
        at[next].Set(pos);
        along[next].Set(heading);
        up[next].Set(normal);
        across[next].Cross(normal, heading);
        if (mirrored) across[next].Mul(-1);
        born[next] = capi.World.ElapsedMilliseconds;
        alive[next] = true;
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
            if (!alive[i]) continue;
            float age = (now - born[i]) / 1000f / Life;
            if (age >= 1)
            {
                alive[i] = false;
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
                prog.RgbaLightIn = lit;
                prog.NormalShaded = 0;
                prog.ExtraGodray = 0;
                prog.SsaoAttn = 0;
                prog.OverlayOpacity = 0;
                prog.AlphaTest = 0.01f;
            }
            float heat = Math.Max(0, 1 - age / Cooling);
            tint.Set(cold.R + (hot.R - cold.R) * heat, cold.G + (hot.G - cold.G) * heat, cold.B + (hot.B - cold.B) * heat, opacity * Math.Min(1, (1 - age) / Fading));
            prog.RgbaTint = tint;
            prog.ExtraGlow = (int)(255 * heat);
            Place(i, cam);
            prog.ModelMatrix = model;
            render.RenderMesh(quad);
        }
        if (prog == null) return;
        prog.Stop();
        render.GlEnableCullFace();
    }

    // quad x -> across, y -> along, z -> surface normal
    void Place(int i, Vec3d cam)
    {
        Column(0, across[i], Size);
        Column(4, along[i], Size);
        Column(8, up[i], 1);
        model[12] = (float)(at[i].X - cam.X);
        model[13] = (float)(at[i].Y - cam.Y);
        model[14] = (float)(at[i].Z - cam.Z);
    }

    void Column(int k, Vec3d v, float scale)
    {
        model[k] = (float)v.X * scale;
        model[k + 1] = (float)v.Y * scale;
        model[k + 2] = (float)v.Z * scale;
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        quad.Dispose();
        white.Dispose();
    }
}
