using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

public class Ripple : ModSystem, IRenderer
{
    const int Half = 64, Wide = Half * 2, RowsAtOnce = 2;

    const int LookUpAndDown = 16;

    const float Seen = 40, RestSeconds = 10;

    readonly int[] ground = new int[Wide * Wide];
    readonly BlockPos at = new(0);
    readonly float[] toWorld = Mat4f.Create();
    readonly Vec3f eye = new();
    ICoreClientAPI capi = null!;
    HeartRenderer hearts = null!;
    LoadedTexture? map;
    Effect? effect;
    BlockEntityHeart? heart;
    BlockPos? foot;
    int row;
    float rest;

    float secondsSinceDeath = -1;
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
        api.Event.BlockTexturesLoaded += () =>
        {
            effect = new(api, this, EnumRenderStage.AfterFinalComposition, "sylvaren-ripple");
            api.Event.RegisterGameTickListener(_ => Choose(), 1000);
        };
    }

    public void Burst(BlockPos dead, int height)
    {
        (secondsSinceDeath, tall) = (0, height);
        if (dead.Equals(foot) && isKnown) return;
        LookAround(dead);
        while (!isKnown) LookAtSomeRows(0);
    }

    public float? GroundAboveFoot(float x, float z)
    {
        int column = ((int)MathF.Floor(z) + Half) * Wide + (int)MathF.Floor(x) + Half;
        return column >= 0 && column < ground.Length && (ground[column] & 255) is > 0 and var up ? up - LookUpAndDown : null;
    }

    void Choose()
    {
        if (secondsSinceDeath >= 0) return;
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
    void LookAtSomeRows(float deltaTime)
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
        (map!.Width, map.Height) = (Wide, Wide);
        capi.Render.LoadOrUpdateTextureFromRgba(ground, false, 0, ref map);
    }

    // red: how high the ground is, 0 for none; green: a trunk or a wall of wood stands on it
    int GroundAt(int x, int z)
    {
        at.Set(foot!.X + x, foot.InternalY + LookUpAndDown, foot.Z + z);
        bool isWood = false;
        for (int up = LookUpAndDown; up >= -LookUpAndDown; up--, at.Y--)
        {
            var block = capi.World.BlockAccessor.GetBlock(at);
            if (block.BlockMaterial == EnumBlockMaterial.Wood) isWood = true;
            else if (block.Id == 0 || block.BlockMaterial == EnumBlockMaterial.Leaves) isWood = false;
            else if (block.IsLiquid()) return 0;
            else if (block.SideSolid[BlockFacing.UP.Index]) return up == LookUpAndDown ? 0 : (up + LookUpAndDown + 1) | (isWood ? 255 : 0) << 8 | 255 << 24;
        }
        return 0;
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (foot == null || heart == null && secondsSinceDeath < 0) return;
        LookAtSomeRows(deltaTime);
        if (!isKnown || effect?.Program is not { } program) return;
        if (secondsSinceDeath >= 0 && (secondsSinceDeath += deltaTime) > DeathWave.Seconds(tall) + DeathWave.Fading)
        {
            secondsSinceDeath = -1;
            heart = null;
            return;
        }
        var render = capi.Render;
        var projection = render.CurrentProjectionMatrix;
        var camera = capi.World.Player.Entity.CameraPos;
        eye.Set((float)(camera.X - foot.X), (float)(camera.Y - foot.InternalY), (float)(camera.Z - foot.Z));
        render.GLDisableDepthTest();
        render.GLDepthMask(false);
        render.GlToggleBlend(true, secondsSinceDeath < 0 ? EnumBlendMode.Glow : EnumBlendMode.PremultipliedAlpha);
        program.Use();
        program.BindTexture2D("depthTex", render.FrameBuffers[(int)EnumFrameBuffer.Primary].DepthTextureId, 0);
        program.BindTexture2D("ground", map!.TextureId, 1);
        program.Uniform("lens", 1 / projection[0], 1 / projection[5]);
        program.Uniform("depth", projection[10], projection[14]);
        program.UniformMatrix("toWorld", Mat4f.Invert(toWorld, render.CameraMatrixOriginf));
        program.Uniform("eye", eye);
        program.Uniform("time", capi.InWorldEllapsedMilliseconds / 1000f % Beat.Seconds);
        program.Uniform("reach", (float)(secondsSinceDeath < 0 ? Grove.Reach(heart!.Height) : DeathWave.Reach(tall)));
        program.Uniform("front", secondsSinceDeath < 0 ? -1 : DeathWave.BlocksReached(secondsSinceDeath, tall));
        program.Uniform("strength", secondsSinceDeath < 0 ? 0 : DeathWave.Strength(secondsSinceDeath, tall));
        program.Uniform("day", capi.World.Calendar.GetDayLightStrength(foot));
        render.RenderMesh(effect.Mesh);
        program.Stop();
        render.GlToggleBlend(true);
        render.GLDepthMask(true);
    }

    public override void Dispose()
    {
        effect?.Dispose();
        map?.Dispose();
    }
}
