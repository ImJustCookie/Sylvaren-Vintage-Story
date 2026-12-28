using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// what moves inside the hearts
public class HeartRenderer : ModSystem, IRenderer
{
    const float Far = 48, FadeOver = 8;

    // just in front of the wood at the bottom of the hole
    const float Out = 0.516f;

    // half the width of the hole, by size of heart
    static readonly float[] holes = [6 / 16f, 12 / 16f, 19 / 16f, 26 / 16f];

    // the wax of an empty heart hardly moves
    const float Slowest = 0.3f;

    // how much of a change of its magic is caught up in a second
    const float CatchUp = 0.5f;

    // how full the lamp looks, and how long its wax has drifted
    sealed class Lamp
    {
        public float Full, Drift;
    }

    readonly Dictionary<BlockEntityHeart, Lamp> hearts = [];
    readonly Vec3f centre = new(), right = new(), tint = new();
    ICoreClientAPI capi = null!;
    MeshRef? quad;
    IShaderProgram? program;

    public double RenderOrder => 0.45;
    public int RenderRange => (int)Far;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.ReloadShader += Load;
        api.Event.BlockTexturesLoaded += () =>
        {
            quad = api.Render.UploadMesh(QuadMeshUtil.GetCustomQuadModelData(-1, -1, 0, 2, 2));
            Load();
            api.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-heart");
        };
    }

    public IEnumerable<BlockEntityHeart> Hearts => hearts.Keys;

    public void Add(BlockEntityHeart heart) => hearts[heart] = new() { Full = heart.Fullness, Drift = heart.Seed % 1000 };

    public void Remove(BlockEntityHeart heart) => hearts.Remove(heart);

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-heart", program);
        return program.Compile();
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (hearts.Count == 0 || program is not { Disposed: false }) return;
        var render = capi.Render;
        var eye = capi.World.Player.Entity.CameraPos;
        bool drawing = false;
        foreach (var (heart, lamp) in hearts)
        {
            lamp.Full += (heart.Fullness - lamp.Full) * Math.Min(1, deltaTime * CatchUp);
            lamp.Drift += deltaTime * (Slowest + (1 - Slowest) * lamp.Full);
            var face = heart.Side.Normalf;
            right.Set(face.Z, 0, -face.X);
            // an even heart is up and right of its block
            float aside = heart.Width % 2 == 0 ? 0.5f : 0;
            centre.Set((float)(heart.Pos.X + 0.5 - eye.X) + face.X * Out + right.X * aside, (float)(heart.Pos.InternalY + 0.5 - eye.Y) + aside, (float)(heart.Pos.Z + 0.5 - eye.Z) + face.Z * Out + right.Z * aside);
            float far = centre.Length();
            if (far > Far || centre.Dot(face) > 0) continue;
            if (!drawing)
            {
                drawing = true;
                program.Use();
                render.GlToggleBlend(false);
                render.GlDisableCullFace();
                program.UniformMatrix("projection", render.CurrentProjectionMatrix);
                program.UniformMatrix("view", render.CameraMatrixOriginf);
                program.Uniform("time", capi.InWorldEllapsedMilliseconds / 1000f);
            }
            tint.Set(heart.Tint[0], heart.Tint[1], heart.Tint[2]);
            program.Uniform("centre", centre);
            program.Uniform("right", right);
            program.Uniform("facing", face);
            program.Uniform("size", holes[heart.Width - 1]);
            program.Uniform("tint", tint);
            program.Uniform("full", lamp.Full);
            program.Uniform("drift", lamp.Drift);
            program.Uniform("fade", GameMath.Clamp((Far - far) / FadeOver, 0, 1));
            render.RenderMesh(quad);
        }
        if (!drawing) return;
        program.Stop();
        render.GlEnableCullFace();
        render.GlToggleBlend(true);
    }

    public override void Dispose()
    {
        if (capi == null) return;
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        quad?.Dispose();
        program?.Dispose();
    }
}
