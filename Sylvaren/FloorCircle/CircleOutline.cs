using System;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public sealed class CircleOutline : IRenderer, IDisposable
{
    readonly ICoreClientAPI capi;
    readonly BlockPos pos;
    readonly Matrixf model = new();
    readonly Vec4f colour = new(1, 1, 1, 1);
    MeshRef? mesh;

    public double RenderOrder => 0.5;
    public int RenderRange => 24;

    public CircleOutline(ICoreClientAPI capi, BlockPos pos)
    {
        this.capi = capi;
        this.pos = pos;
        capi.Event.RegisterRenderer(this, EnumRenderStage.AfterFinalComposition, "sylvaren-circle");
    }

    public void Update(Circle circle)
    {
        mesh?.Dispose();
        mesh = null;
        if (circle.IsClosed) return;

        var lines = new MeshData(24, 36, false, false, true, false);
        lines.SetMode(EnumDrawMode.Lines);
        var missing = Cube(capi.ColorPreset.GetColor("voxelColorGreen"));
        var stray = Cube(capi.ColorPreset.GetColor("voxelColorOrange"));
        for (int x = 0; x < Layout.Size; x++)
            for (int z = 0; z < Layout.Size; z++)
            {
                bool wanted = Layout.InRing(x, z), drawn = circle.HasChalk(x, z);
                if (wanted == drawn) continue;
                var cube = (wanted ? missing : stray).Clone();
                cube.Translate(x / 16f - 1, 0.001f, z / 16f - 1);
                lines.AddMeshData(cube);
            }
        if (lines.VerticesCount > 0) mesh = capi.Render.UploadMesh(lines);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (mesh == null || capi.World.Player.InventoryManager.ActiveHotbarSlot?.Itemstack?.Collectible.Code.Path != "stone-chalk") return;

        var render = capi.Render;
        var camera = capi.World.Player.Entity.CameraPos;
        model.Set(render.CameraMatrixOriginf).Translate(pos.X - camera.X, pos.Y - camera.Y, pos.Z - camera.Z);
        double distance = Math.Sqrt(capi.World.Player.Entity.Pos.SquareDistanceTo(pos.X + 0.5, pos.Y, pos.Z + 0.5));
        colour.A = 1 - GameMath.Clamp((float)distance / 5 - 1, 0, 1);

        render.LineWidth = capi.Settings.Float["wireframethickness"];
        render.GLEnableDepthTest();
        render.GlToggleBlend(true);
        var shader = render.GetEngineShader(EnumShaderProgram.Wireframe);
        shader.Use();
        shader.Uniform("origin", new Vec3f());
        shader.UniformMatrix("projectionMatrix", render.CurrentProjectionMatrix);
        shader.UniformMatrix("modelViewMatrix", model.Values);
        shader.Uniform("colorIn", colour);
        render.RenderMesh(mesh);
        shader.Stop();
        render.LineWidth = 1.6f;
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        mesh?.Dispose();
    }

    // a voxel half a pixel high, as the line cube runs from -1 to 1
    static MeshData Cube(int colour)
    {
        var cube = LineMeshUtil.GetCube(colour);
        for (int i = 0; i < cube.xyz.Length; i += 3)
        {
            cube.xyz[i] = cube.xyz[i] / 32 + 1 / 32f;
            cube.xyz[i + 1] = cube.xyz[i + 1] / 64 + 1 / 64f;
            cube.xyz[i + 2] = cube.xyz[i + 2] / 32 + 1 / 32f;
        }
        return cube;
    }
}
