using System;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// at each beat a faint light runs over the garden of the nearest tree, and a great one when it dies
public class Ripple : ModSystem, IRenderer
{
    const int Half = 64, Wide = Half * 2, RowsAtOnce = 2;

    // how far above and below the foot the ground is looked for
    const int Depth = 16;

    const float Seen = 40, RestSeconds = 10;

    readonly int[] ground = new int[Wide * Wide];
    readonly BlockPos at = new(0);
    readonly float[] toWorld = Mat4f.Create();
    readonly Vec3f eye = new();
    ICoreClientAPI capi = null!;
    HeartRenderer hearts = null!;
    LoadedTexture map = null!;
    MeshRef? quad;
    IShaderProgram? program;
    BlockEntityHeart? heart;
    BlockPos? foot;
    int row;
    float rest;

    // seconds since its tree died, under 0 while it lives
    float burst = -1;
    int tall;
    bool isKnown;

    public double RenderOrder => 0.4;
    public int RenderRange => 0;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        hearts = api.ModLoader.GetModSystem<HeartRenderer>();
        map = new(api);
        api.Event.ReloadShader += Load;
        api.Event.BlockTexturesLoaded += () =>
        {
            quad = api.Render.UploadMesh(QuadMeshUtil.GetCustomQuadModelData(-1, -1, 0, 2, 2));
            Load();
            api.Event.RegisterRenderer(this, EnumRenderStage.AfterFinalComposition, "sylvaren-ripple");
            api.Event.RegisterGameTickListener(_ => Choose(), 1000);
        };
    }

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-ripple", program);
        return program.Compile();
    }

    public void Burst(BlockPos dead, int height)
    {
        (burst, tall) = (0, height);
        if (dead.Equals(foot) && isKnown) return;
        LookAround(dead);
        // it cannot wait for its land
        while (!isKnown) Look(0);
    }

    // above the foot, null where there is none
    public float? GroundUnder(float x, float z)
    {
        int column = ((int)MathF.Floor(z) + Half) * Wide + (int)MathF.Floor(x) + Half;
        return column >= 0 && column < ground.Length && (ground[column] & 255) is > 0 and var up ? up - Depth : null;
    }

    void Choose()
    {
        if (burst >= 0) return;
        var me = capi.World.Player.Entity.Pos;
        double nearest = double.MaxValue;
        heart = null;
        foreach (var one in hearts.Hearts)
        {
            double far = me.DistanceTo(one.Pos.ToVec3d());
            if (one.Foot == null || far >= nearest || far > Grove.Reach(one.Height) + Seen) continue;
            nearest = far;
            heart = one;
        }
        if (heart?.Foot is not { } under || under.Equals(foot)) return;
        LookAround(under);
    }

    void LookAround(BlockPos under)
    {
        foot = under.Copy();
        isKnown = false;
        row = 0;
        rest = 0;
    }

    // a few rows a frame, or the game stutters
    void Look(float deltaTime)
    {
        if (rest > 0)
        {
            rest -= deltaTime;
            return;
        }
        for (int z = row; z < row + RowsAtOnce; z++)
            for (int x = 0; x < Wide; x++) ground[z * Wide + x] = GroundAt(x - Half, z - Half);
        row += RowsAtOnce;
        if (row < Wide) return;
        row = 0;
        rest = RestSeconds;
        isKnown = true;
        (map.Width, map.Height) = (Wide, Wide);
        capi.Render.LoadOrUpdateTextureFromRgba(ground, false, 0, ref map);
    }

    // red: how high the ground is, 0 for none; green: a trunk or a wall of wood stands on it
    int GroundAt(int x, int z)
    {
        at.Set(foot!.X + x, foot.InternalY + Depth, foot.Z + z);
        bool isWood = false;
        for (int up = Depth; up >= -Depth; up--, at.Y--)
        {
            var block = capi.World.BlockAccessor.GetBlock(at);
            if (block.BlockMaterial == EnumBlockMaterial.Wood) isWood = true;
            else if (block.Id == 0 || block.BlockMaterial == EnumBlockMaterial.Leaves) isWood = false;
            else if (block.IsLiquid()) return 0;
            else if (block.SideSolid[BlockFacing.UP.Index]) return up == Depth ? 0 : (up + Depth + 1) | (isWood ? 255 : 0) << 8 | 255 << 24;
        }
        return 0;
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (foot == null || heart == null && burst < 0) return;
        Look(deltaTime);
        if (!isKnown || program is not { Disposed: false }) return;
        if (burst >= 0 && (burst += deltaTime) > DeathWave.Seconds(tall) + DeathWave.Fading)
        {
            burst = -1;
            heart = null;
            return;
        }
        var render = capi.Render;
        var projection = render.CurrentProjectionMatrix;
        var camera = capi.World.Player.Entity.CameraPos;
        eye.Set((float)(camera.X - foot.X), (float)(camera.Y - foot.InternalY), (float)(camera.Z - foot.Z));
        render.GLDisableDepthTest();
        render.GLDepthMask(false);
        render.GlToggleBlend(true, burst < 0 ? EnumBlendMode.Glow : EnumBlendMode.PremultipliedAlpha);
        program.Use();
        program.BindTexture2D("depthTex", render.FrameBuffers[(int)EnumFrameBuffer.Primary].DepthTextureId, 0);
        program.BindTexture2D("ground", map.TextureId, 1);
        program.Uniform("lens", 1 / projection[0], 1 / projection[5]);
        program.Uniform("depth", projection[10], projection[14]);
        program.UniformMatrix("toWorld", Mat4f.Invert(toWorld, render.CameraMatrixOriginf));
        program.Uniform("eye", eye);
        program.Uniform("time", capi.InWorldEllapsedMilliseconds / 1000f % Beat.Seconds);
        program.Uniform("reach", (float)(burst < 0 ? Grove.Reach(heart!.Height) : DeathWave.Reach(tall)));
        program.Uniform("front", burst < 0 ? -1 : DeathWave.Front(burst, tall));
        program.Uniform("strength", burst < 0 ? 0 : DeathWave.Strength(burst, tall));
        program.Uniform("day", capi.World.Calendar.GetDayLightStrength(foot));
        render.RenderMesh(quad);
        program.Stop();
        render.GlToggleBlend(true);
        render.GLDepthMask(true);
    }

    public override void Dispose()
    {
        if (capi == null) return;
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        map.Dispose();
        quad?.Dispose();
        program?.Dispose();
    }
}
