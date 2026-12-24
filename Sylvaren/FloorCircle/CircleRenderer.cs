using System;
using Cairo;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public sealed class CircleRenderer : IRenderer, IDisposable
{
    const int TexturePixels = 32 * 3;
    const float Lift = 0.1f / 16;
    const int Glow = 120;

    readonly ICoreClientAPI capi;
    readonly BlockPos pos;
    readonly MeshRef quad;
    readonly Matrixf model = new();
    LoadedTexture texture;

    public double RenderOrder => 0.5;
    public int RenderRange => 48;

    public CircleRenderer(ICoreClientAPI capi, BlockPos pos)
    {
        this.capi = capi;
        this.pos = pos;
        texture = new LoadedTexture(capi);
        quad = capi.Render.UploadMesh(FlatQuad());
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-circle");
    }

    public void Update(Circle circle, CircleView view = default)
    {
        using var surface = new ImageSurface(Format.Argb32, TexturePixels, TexturePixels);
        using (var ctx = new Context(surface)) CirclePainter.DrawCircle(ctx, TexturePixels, circle, view);
        capi.Gui.LoadOrUpdateCairoTexture(surface, false, ref texture);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (!capi.Render.DefaultFrustumCuller.SphereInFrustum(pos.X + 0.5, pos.Y, pos.Z + 0.5, 2.2)) return;
        var render = capi.Render;
        var camera = capi.World.Player.Entity.CameraPos;
        render.GlDisableCullFace();
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        var shader = render.PreparedStandardShader(pos.X, pos.Y, pos.Z);
        shader.Tex2D = texture.TextureId;
        shader.AlphaTest = 0.05f;
        shader.NormalShaded = 0;
        shader.ExtraGodray = 0;
        shader.SsaoAttn = 0;
        shader.OverlayOpacity = 0;
        shader.RgbaLightIn = capi.World.BlockAccessor.GetLightRGBs(pos);
        // only temporal chalk writes a circle
        shader.ExtraGlow = Glow;
        shader.ModelMatrix = model.Identity().Translate(pos.X - 1 - camera.X, pos.Y + Lift - camera.Y, pos.Z - 1 - camera.Z).Scale(3, 1, 3).Values;
        shader.ViewMatrix = render.CameraMatrixOriginf;
        shader.ProjectionMatrix = render.CurrentProjectionMatrix;
        render.RenderMesh(quad);
        shader.ExtraGlow = 0;
        shader.Stop();
        render.GlToggleBlend(true);
        render.GlEnableCullFace();
    }

    static MeshData FlatQuad()
    {
        var mesh = new MeshData(4, 6, false, true, true, true);
        mesh.AddVertex(0, 0, 0, 0, 0, ColorUtil.WhiteArgb);
        mesh.AddVertex(1, 0, 0, 1, 0, ColorUtil.WhiteArgb);
        mesh.AddVertex(1, 0, 1, 1, 1, ColorUtil.WhiteArgb);
        mesh.AddVertex(0, 0, 1, 0, 1, ColorUtil.WhiteArgb);
        mesh.AddIndices([0, 1, 2, 0, 2, 3]);
        return mesh;
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        quad.Dispose();
        texture.Dispose();
    }
}
