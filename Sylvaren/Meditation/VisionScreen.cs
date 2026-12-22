using Sylvaren.FloorCircle;
using Sylvaren.Ritual;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Sylvaren.Meditation;

public sealed class VisionScreen : IRenderer
{
    const float Seconds = 2;

    readonly ICoreClientAPI capi;
    readonly MeshRef quad;
    IShaderProgram? program;
    float strength;
    bool focused, meditating;

    public float Strength => strength;

    public double RenderOrder => 0.5;
    public int RenderRange => 0;

    public VisionScreen(ICoreClientAPI capi)
    {
        this.capi = capi;
        quad = capi.Render.UploadMesh(QuadMeshUtil.GetCustomQuadModelData(-1, -1, 0, 2, 2));
        Load();
        capi.Event.ReloadShader += Load;
        capi.Event.RegisterRenderer(this, EnumRenderStage.AfterFinalComposition, "sylvaren-vision-screen");
    }

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-vision", program);
        return program.Compile();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (capi.World.Player?.Entity is not { } entity) return;
        bool focus = entity.WatchedAttributes.GetBool(Focus.Attribute);
        if (focus != focused)
        {
            focused = focus;
            meditating = focus && BlockEntityCircle.At(capi.World, entity.Pos.AsBlockPos) is { Circle.IsMeditation: true };
        }
        strength = GameMath.Clamp(strength + (meditating ? deltaTime : -deltaTime) / Seconds, 0, 1);
        if (strength <= 0 || program == null || capi.Shader.GetProgram((int)EnumShaderProgram.Blit) is not { } blit) return;

        var render = capi.Render;
        var primary = render.FrameBuffers[(int)EnumFrameBuffer.Primary];
        var luma = render.FrameBuffers[(int)EnumFrameBuffer.Luma];
        var projection = render.CurrentProjectionMatrix;
        render.GlToggleBlend(false);
        render.GLDisableDepthTest();

        render.CurrentFrameBuffer = luma;
        program.Use();
        program.BindTexture2D("scene", primary.ColorTextureIds[0], 0);
        program.BindTexture2D("depthTex", primary.DepthTextureId, 1);
        program.Uniform("strength", strength);
        program.Uniform("time", capi.World.ElapsedMilliseconds / 1000f);
        program.Uniform("lens", 1 / projection[0], 1 / projection[5]);
        program.Uniform("zNear", render.ShaderUniforms.ZNear);
        program.Uniform("zFar", render.ShaderUniforms.ZFar);
        render.RenderMesh(quad);
        program.Stop();

        render.CurrentFrameBuffer = primary;
        blit.Use();
        blit.BindTexture2D("scene", luma.ColorTextureIds[0], 0);
        render.RenderMesh(quad);
        blit.Stop();
        render.GlToggleBlend(true);
    }

    public void Dispose()
    {
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        quad.Dispose();
        program?.Dispose();
    }
}
