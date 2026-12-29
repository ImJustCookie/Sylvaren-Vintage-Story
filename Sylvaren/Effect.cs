using Vintagestory.API.Client;

namespace Sylvaren;

public sealed class Effect : IDisposable
{
    readonly ICoreClientAPI capi;
    readonly IRenderer owner;
    readonly EnumRenderStage stage;
    readonly string name;
    IShaderProgram? program;

    public Effect(ICoreClientAPI capi, IRenderer owner, EnumRenderStage stage, string name, MeshData? mesh = null)
    {
        (this.capi, this.owner, this.stage, this.name) = (capi, owner, stage, name);
        Mesh = capi.Render.UploadMesh(mesh ?? QuadMeshUtil.GetCustomQuadModelData(-1, -1, 0, 2, 2));
        Load();
        capi.Event.ReloadShader += Load;
        capi.Event.RegisterRenderer(owner, stage, name);
    }

    public MeshRef Mesh { get; }

    public IShaderProgram? Program => program is { Disposed: false } ? program : null;

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram(name, program);
        return program.Compile();
    }

    public void BeginInWorld(IShaderProgram program, bool blend)
    {
        program.Use();
        capi.Render.GlToggleBlend(blend);
        capi.Render.GlDisableCullFace();
        program.UniformMatrix("projection", capi.Render.CurrentProjectionMatrix);
        program.UniformMatrix("view", capi.Render.CameraMatrixOriginf);
    }

    public void Dispose()
    {
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(owner, stage);
        Mesh.Dispose();
        program?.Dispose();
    }
}
