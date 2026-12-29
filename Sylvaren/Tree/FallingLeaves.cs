using System;
using System.Collections.Generic;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// a few leaves and flowers come off the crowns around the player
public class FallingLeaves : ModSystem, IRenderer
{
    const int Most = 900, Usual = 260, Around = 22, Above = 45, Below = 3, TooFar = 60;
    const float PerSecond = 20, DyingShare = 0.2f;

    // nine pixels, as big as those of the crown; five drawings, leaves more often than flowers
    const float Half = 4.5f / 32;
    static readonly int[] drawings = [0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 4, 4, 4];

    sealed record Fallen(FallingLeaf Leaf, int Drawing, Vec3f Tint)
    {
        public Vec4f Light { get; set; } = new();
    }

    readonly List<Fallen> leaves = [];
    readonly MeshData mesh = new(Most * 4, Most * 6, false, true, true, false);
    readonly Random random = new();
    readonly BlockPos at = new(0);
    ICoreClientAPI capi = null!;
    LeafTint tints = null!;
    MeshRef? shown;
    IShaderProgram? program;
    readonly List<(BlockPos Foot, int Height, float Seconds)> dying = [];
    float owed;

    public double RenderOrder => 0.46;
    public int RenderRange => Around;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        tints = api.ModLoader.GetModSystem<LeafTint>();
        for (int n = 0; n < Most; n++)
        {
            for (int corner = 0; corner < 4; corner++) mesh.AddVertex(0, 0, 0, 0, 0, -1);
            mesh.AddIndices(n * 4, n * 4 + 1, n * 4 + 2, n * 4, n * 4 + 2, n * 4 + 3);
        }
        api.Event.ReloadShader += Load;
        api.Event.BlockTexturesLoaded += () =>
        {
            shown = api.Render.UploadMesh(mesh);
            Load();
            api.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-falling-leaves");
        };
    }

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-leaf", program);
        return program.Compile();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        var eye = capi.World.Player.Entity.CameraPos;
        if (!capi.IsGamePaused) Pass(Math.Min(deltaTime, 0.1f), eye);
        if (leaves.Count == 0 || program is not { Disposed: false } || shown == null) return;
        var render = capi.Render;
        for (int n = 0; n < leaves.Count; n++) Lay(n, leaves[n], eye, render.AmbientColor);
        mesh.VerticesCount = leaves.Count * 4;
        mesh.IndicesCount = leaves.Count * 6;
        render.UpdateMesh(shown, mesh);
        program.Use();
        render.GlDisableCullFace();
        render.GlToggleBlend(false);
        program.BindTexture2D("leaf", render.GetOrLoadTexture(new AssetLocation("sylvaren:textures/block/aethorn/leaves/fall.png")), 0);
        program.UniformMatrix("projection", render.CurrentProjectionMatrix);
        program.UniformMatrix("view", render.CameraMatrixOriginf);
        render.RenderMesh(shown);
        program.Stop();
        render.GlEnableCullFace();
        render.GlToggleBlend(true);
    }

    void Pass(float seconds, Vec3d eye)
    {
        if (tints.IsNearATree(eye))
            for (owed += seconds * PerSecond; owed >= 1; owed--)
                if (leaves.Count < Usual) Shed(eye, eye.X, eye.Z, Around);
        for (int n = dying.Count - 1; n >= 0; n--)
        {
            var (foot, height, passed) = dying[n];
            float whole = Shedding.Seconds(height);
            // fewer and fewer: a thin crown is often missed
            for (int many = GameMath.RoundRandom(capi.World.Rand, seconds / whole * (height * height + 200) * DyingShare); many > 0 && leaves.Count < Most; many--) ShedFrom(foot, height);
            dying[n] = (foot, height, passed + seconds);
            if (passed + seconds >= whole) dying.RemoveAt(n);
        }
        if (leaves.Count == 0) return;
        var wind = capi.World.BlockAccessor.GetWindSpeedAt(eye);
        for (int n = leaves.Count - 1; n >= 0; n--)
        {
            var leaf = leaves[n].Leaf;
            leaf.Pass(seconds, wind.X, wind.Z);
            if (leaf.IsGone || Math.Abs(eye.X - leaf.X) + Math.Abs(eye.Z - leaf.Z) > TooFar)
            {
                leaves.RemoveAt(n);
                continue;
            }
            at.Set((int)Math.Floor(leaf.X), (int)Math.Floor(leaf.Y), (int)Math.Floor(leaf.Z));
            if (!leaf.IsDown && Top(leaf) is { } top) leaf.LandOn(top);
            // light changes slowly
            if (leaves[n].Light.A == 0 || random.Next(12) == 0) leaves[n].Light = capi.World.BlockAccessor.GetLightRGBs(at);
        }
    }

    // all a dying tree has left
    public void Shower(BlockPos foot, int height) => dying.Add((foot, height, 0));

    // from under a crown somewhere around
    void Shed(Vec3d eye, double nearX, double nearZ, int wide)
    {
        int x = (int)Math.Floor(nearX) + random.Next(-wide, wide + 1), z = (int)Math.Floor(nearZ) + random.Next(-wide, wide + 1);
        var blocks = capi.World.BlockAccessor;
        for (int y = (int)eye.Y - Below; y < eye.Y + Above; y++)
        {
            var block = blocks.GetBlock(at.Set(x, y, z));
            if (block.Id == 0 || tints.TintOf(block) is not { } tint) continue;
            if (blocks.GetBlock(at.Set(x, y - 1, z)).Id != 0) return;
            LetGo(x, y - 0.05, z, tint, 1);
            return;
        }
    }

    // from anywhere in a crown that dies
    void ShedFrom(BlockPos foot, int height)
    {
        float turn = random.NextSingle() * MathF.Tau, far = MathF.Sqrt(random.NextSingle()) * DeathWave.Reach(height);
        for (int tries = 0; tries < 4; tries++)
        {
            at.Set(foot.X + (int)(MathF.Cos(turn) * far), foot.Y + random.Next(height / 5, height + 4), foot.Z + (int)(MathF.Sin(turn) * far));
            var block = capi.World.BlockAccessor.GetBlock(at);
            if (block.Id == 0 || tints.TintOf(block) is not { } tint) continue;
            LetGo(at.X, at.Y, at.Z, tint, 1.4f + 1.2f * random.NextSingle());
            return;
        }
    }

    void LetGo(int x, double y, int z, Vec3f tint, float haste)
    {
        float shade = 0.88f + 0.2f * random.NextSingle();
        var leaf = new FallingLeaf(x + random.NextDouble(), y, z + random.NextDouble(), random.NextSingle() * 6, 1 + 1.4f * random.NextSingle(), haste);
        leaves.Add(new(leaf, drawings[random.Next(drawings.Length)], new(tint.X * shade, tint.Y * shade, tint.Z * shade)));
    }

    // of the water or the block it has come into, null in the air
    double? Top(FallingLeaf leaf)
    {
        var blocks = capi.World.BlockAccessor;
        var water = blocks.GetBlock(at, BlockLayersAccess.Fluid);
        double top = water.IsLiquid() ? at.Y + water.LiquidLevel / 8.0 : double.MinValue;
        foreach (var box in blocks.GetBlock(at).GetCollisionBoxes(blocks, at) ?? [])
            if (box.Contains(leaf.X - at.X, leaf.Y - at.Y, leaf.Z - at.Z)) top = Math.Max(top, at.Y + box.Y2);
        return top >= leaf.Y ? top : null;
    }

    void Lay(int n, Fallen fallen, Vec3d eye, Vec3f sun)
    {
        var leaf = fallen.Leaf;
        var (across, along) = leaf.Sides();
        float size = Half * leaf.Size, x = (float)(leaf.X - eye.X), y = (float)(leaf.Y - eye.Y), z = (float)(leaf.Z - eye.Z);
        var light = fallen.Light;
        byte r = Lit(fallen.Tint.X, light.R, sun.X * light.A), g = Lit(fallen.Tint.Y, light.G, sun.Y * light.A), b = Lit(fallen.Tint.Z, light.B, sun.Z * light.A);
        for (int corner = 0; corner < 4; corner++)
        {
            bool right = corner is 1 or 2, up = corner > 1;
            float u = right ? size : -size, v = up ? size : -size;
            int i = n * 4 + corner;
            mesh.xyz[i * 3] = x + across.X * u + along.X * v;
            mesh.xyz[i * 3 + 1] = y + across.Y * u + along.Y * v;
            mesh.xyz[i * 3 + 2] = z + across.Z * u + along.Z * v;
            mesh.Uv[i * 2] = fallen.Drawing + (right ? 0.999f : 0.001f);
            mesh.Uv[i * 2 + 1] = up ? 0.999f : 0.001f;
            mesh.Rgba[i * 4] = r;
            mesh.Rgba[i * 4 + 1] = g;
            mesh.Rgba[i * 4 + 2] = b;
            mesh.Rgba[i * 4 + 3] = 255;
        }
    }

    static byte Lit(float tint, float block, float sky) => (byte)(255 * Math.Clamp(tint * Math.Max(0.16f, Math.Max(block, sky)), 0, 1));

    public override void Dispose()
    {
        if (capi == null) return;
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        shown?.Dispose();
        program?.Dispose();
    }
}
