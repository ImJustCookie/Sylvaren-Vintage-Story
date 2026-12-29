using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// what a player sees as they bond: the magic of the lamp breathes on the edges of their sight, comes over once and goes
public class Gift : ModSystem, IRenderer
{
    const float Travel = 0.8f, Shake = 0.25f;
    const int PerBeat = 14, Last = 60;

    readonly Vec3f tint = new();
    ICoreClientAPI capi = null!;
    MeshRef? quad;
    IShaderProgram? program;
    Vec3d heart = new();
    int color;
    float seconds = Pact.Seconds;

    public double RenderOrder => 0.9;
    public int RenderRange => 0;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.ReloadShader += Load;
        api.Event.BlockTexturesLoaded += () =>
        {
            quad = api.Render.UploadMesh(QuadMeshUtil.GetCustomQuadModelData(-1, -1, 0, 2, 2));
            Load();
            api.Event.RegisterRenderer(this, EnumRenderStage.AfterFinalComposition, "sylvaren-gift");
        };
    }

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-gift", program);
        return program.Compile();
    }

    public void Begin(Vec3d from, float[] of, float since)
    {
        (heart, color, seconds) = (from, LastBreath.ColorOf(of), since);
        tint.Set(of[0], of[1], of[2]);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (seconds >= Pact.Seconds) return;
        float before = seconds;
        seconds += deltaTime;
        for (int beat = 0; beat < Pact.Beats; beat++)
            if (Passes(before, Pact.BeatAt(beat))) Beat();
        if (Passes(before, Pact.Last)) Strike();
        if (Passes(before, Pact.Leaves)) Rise();
        float near = Pact.Near(seconds);
        if (near <= 0 || program is not { Disposed: false }) return;
        var render = capi.Render;
        render.GLDisableDepthTest();
        render.GLDepthMask(false);
        render.GlToggleBlend(true);
        program.Use();
        program.Uniform("tint", tint);
        program.Uniform("screen", (float)render.FrameWidth, (float)render.FrameHeight);
        program.Uniform("time", seconds);
        program.Uniform("near", near);
        program.Uniform("pulse", Pact.Pulse(seconds));
        program.Uniform("blow", Pact.Blow(seconds));
        render.RenderMesh(quad);
        program.Stop();
        render.GLDepthMask(true);
    }

    bool Passes(float before, float moment) => before < moment && seconds >= moment;

    // motes leave the heart for the player
    void Beat()
    {
        capi.World.PlaySoundAt(new AssetLocation("game:sounds/thud"), capi.World.Player.Entity, null, false, 8);
        var way = (Chest() - heart).ToVec3f() * (1 / Travel);
        Let(PerBeat, heart.AddCopy(-0.2, -0.2, -0.2), heart.AddCopy(0.2, 0.2, 0.2), way.AddCopy(-0.25f, -0.15f, -0.25f), way.AddCopy(0.25f, 0.35f, 0.25f), Travel);
    }

    void Strike()
    {
        capi.World.AddCameraShake(Shake);
        capi.World.PlaySoundAt(new AssetLocation("game:sounds/effect/deepbell"), capi.World.Player.Entity, null, false, 16, 0.5f);
    }

    // and rise around them
    void Rise()
    {
        capi.World.PlaySoundAt(new AssetLocation("game:sounds/voice/harp/5"), capi.World.Player.Entity, null, false, 16, 0.5f);
        var feet = capi.World.Player.Entity.Pos.XYZ;
        Let(Last, feet.AddCopy(-0.9, 0, -0.9), feet.AddCopy(0.9, 0.4, 0.9), new(-0.1f, 0.5f, -0.1f), new(0.1f, 1.4f, 0.1f), 1.8f);
    }

    Vec3d Chest() => capi.World.Player.Entity.Pos.XYZ.Add(0, capi.World.Player.Entity.LocalEyePos.Y - 0.4, 0);

    void Let(int many, Vec3d from, Vec3d to, Vec3f slowest, Vec3f fastest, float life) =>
        capi.World.SpawnParticles(new SimpleParticleProperties(many, many, color, from, to, slowest, fastest, life, 0, 0.1f, 0.25f)
        {
            VertexFlags = 160,
            WithTerrainCollision = false,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -200 / life),
        });

    public override void Dispose()
    {
        if (capi == null) return;
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        quad?.Dispose();
        program?.Dispose();
    }
}
