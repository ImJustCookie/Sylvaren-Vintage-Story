using Cairo;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public sealed class CircleRenderer : IRenderer, IDisposable
{
    const int TexturePixels = 32 * 3;
    const float Lift = 0.1f / 16;
    const int Glow = 120, EmberEvery = 50;

    readonly ICoreClientAPI capi;
    readonly BlockPos pos;
    readonly MeshRef quad;
    readonly Matrixf model = new();
    readonly Vec3f unlit = new(1, 1, 1);
    readonly Vec4f selfLit = new(1, 1, 1, 1);
    LoadedTexture texture, fire;
    CircleEmber? ember;
    EmberSparks? sparks;
    long litAt, paintedAt;

    public double RenderOrder => 0.5;
    public int RenderRange => 48;

    public CircleRenderer(ICoreClientAPI capi, BlockPos pos)
    {
        this.capi = capi;
        this.pos = pos;
        (texture, fire) = (new(capi), new(capi));
        quad = capi.Render.UploadMesh(FlatQuad());
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-circle");
    }

    public void Update(Circle circle, CircleView view = default)
    {
        if (ember != null) return;
        using var surface = new ImageSurface(Format.Argb32, TexturePixels, TexturePixels);
        using (var ctx = new Context(surface)) CirclePainter.Draw(ctx, TexturePixels, circle, view);
        capi.Gui.LoadOrUpdateCairoTexture(surface, false, ref texture);
    }

    public void Ignite(Circle circle, CircleView view, float[] tint, bool dies)
    {
        PutOut();
        ember = new CircleEmber(TexturePixels, circle, view, tint, dies);
        sparks = new EmberSparks(capi, pos, ember, tint);
        litAt = capi.ElapsedMilliseconds;
    }

    public void PutOut()
    {
        sparks?.Dispose();
        (ember, sparks) = (null, null);
    }

    void PaintEmber()
    {
        if (ember == null || capi.ElapsedMilliseconds - paintedAt < EmberEvery) return;
        paintedAt = capi.ElapsedMilliseconds;
        double done = (paintedAt - litAt) / (double)Kindle.Millis;
        using var ground = new ImageSurface(Format.Argb32, TexturePixels, TexturePixels);
        using var hot = new ImageSurface(Format.Argb32, TexturePixels, TexturePixels);
        ember.Paint(ground, hot, done);
        capi.Gui.LoadOrUpdateCairoTexture(ground, false, ref texture);
        capi.Gui.LoadOrUpdateCairoTexture(hot, false, ref fire);
        sparks?.Throw(done);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (!capi.Render.DefaultFrustumCuller.SphereInFrustum(pos.X + 0.5, pos.Y, pos.Z + 0.5, 2.2)) return;
        PaintEmber();
        var render = capi.Render;
        var camera = capi.World.Player.Entity.CameraPos;
        render.GlDisableCullFace();
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        var shader = render.UseFlatShader(pos.X, pos.Y, pos.Z);
        shader.Tex2D = texture.TextureId;
        shader.AlphaTest = 0.05f;
        shader.RgbaLightIn = capi.World.BlockAccessor.GetLightRGBs(pos);
        shader.ExtraGlow = Glow;
        shader.ModelMatrix = model.Identity().Translate(pos.X - 1 - camera.X, pos.Y + Lift - camera.Y, pos.Z - 1 - camera.Z).Scale(3, 1, 3).Values;
        render.RenderMesh(quad);
        if (ember != null)
        {
            shader.Tex2D = fire.TextureId;
            shader.RgbaAmbientIn = unlit;
            shader.RgbaLightIn = selfLit;
            shader.ModelMatrix = model.Translate(0, Lift, 0).Values;
            render.RenderMesh(quad);
        }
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
        fire.Dispose();
        PutOut();
    }
}
