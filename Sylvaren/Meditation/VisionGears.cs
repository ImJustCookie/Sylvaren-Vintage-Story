using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Meditation;

public sealed class VisionGears : IRenderer
{
    sealed record Gear(Vec3d At, float Turn, float Tilt, float Speed, float Size);

    readonly ICoreClientAPI capi;
    readonly VisionScreen screen;
    readonly List<Gear> gears = [];
    readonly Matrixf matrix = new();
    readonly Vec4f light = new(1, 1, 1, 1), rust = new(0.78f, 0.6f, 0.5f, 1);
    readonly BlockPos probe = new(0);
    MultiTextureMeshRef? mesh;
    float raised, counter;

    public double RenderOrder => 1;
    public int RenderRange => 100;

    public VisionGears(ICoreClientAPI capi, VisionScreen screen)
    {
        this.capi = capi;
        this.screen = screen;
        capi.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-gears");
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (capi.IsGamePaused) deltaTime = 0;
        raised += (screen.Strength - raised) * Math.Min(1, deltaTime);
        if (raised < 0.01f || (mesh == null && !Load())) return;
        var pos = capi.World.Player.Entity.Pos;
        var render = capi.Render;
        var prog = render.PreparedStandardShader((int)pos.X, (int)pos.Y, (int)pos.Z);
        prog.ViewMatrix = render.CameraMatrixOriginf;
        prog.ProjectionMatrix = render.CurrentProjectionMatrix;
        prog.RgbaLightIn = light;
        prog.RgbaTint = rust;
        prog.NormalShaded = 1;
        // far past the view distance, so the usual fog would swallow them
        prog.FogDensityIn = 0.0004f;
        prog.FogMinIn = 0;
        prog.ExtraGodray = 0;
        prog.SsaoAttn = 0;
        prog.AlphaTest = 0.05f;
        // the standard shader fades out everything past the view distance
        prog.Uniform("viewDistance", 1e5f);
        foreach (var gear in gears)
        {
            probe.Set((int)(gear.At.X + pos.X), 0, (int)(gear.At.Z + pos.Z));
            gear.At.Y = Math.Max(gear.At.Y, capi.World.BlockAccessor.GetTerrainMapheightAt(probe));
            float x = (float)gear.At.X, y = (float)(gear.At.Y - pos.Y - (1 - raised) * gear.Size * 1.5f), z = (float)gear.At.Z;
            prog.ModelMatrix = matrix.Identity().Translate(x, y, z).RotateY(gear.Turn).RotateX(gear.Tilt + GameMath.PIHALF)
                .Scale(gear.Size, gear.Size, gear.Size).Translate(0.5f, 0.5f, 0.5f).RotateY(counter * gear.Speed).Translate(-0.5f, -0.5f, -0.5f).Values;
            render.RenderMultiTextureMesh(mesh, "tex");
        }
        prog.Stop();
        counter = GameMath.Mod(counter + deltaTime, GameMath.PI * 200);
    }

    // laid out like the game's GearRenderer, but none too close, too big or standing still
    bool Load()
    {
        var shape = Shape.TryGet(capi, "shapes/block/machine/machinegear2.json");
        var block = capi.World.GetBlock(new AssetLocation("platepile"));
        if (shape == null || block == null) return false;
        capi.Tesselator.TesselateShape(block, shape, out var data);
        mesh = capi.Render.UploadMultiTextureMesh(data);
        var rand = capi.World.Rand;
        double angle = rand.NextDouble() * GameMath.TWOPI, step = GameMath.TWOPI / 6;
        for (int i = 0; i < 6; i++)
        {
            double far = (200 + rand.NextDouble() * 250) * 5;
            angle += step + rand.NextDouble() * step * 0.1 - step * 0.05;
            float size = (20 + (float)rand.NextDouble() * 12) * 15;
            gears.Add(new Gear(new Vec3d(Math.Sin(angle) * far, size / 2, Math.Cos(angle) * far), (float)(rand.NextDouble() * GameMath.TWOPI),
                (float)(rand.NextDouble() - 0.5), 0.06f + (float)rand.NextDouble() * 0.14f, size));
        }
        return true;
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        mesh?.Dispose();
    }
}
