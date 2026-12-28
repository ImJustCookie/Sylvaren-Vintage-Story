using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// the runes in the bark of the trees
public class RuneRenderer : ModSystem, IRenderer
{
    const float Far = 48, FadeOver = 8, MotesWithin = 24;

    // just in front of the bark
    const float Out = 0.004f;

    // seconds for a rune to light up
    const float Wake = 1.5f;

    const int LookEvery = 500, MoteEvery = 900, MostPictures = 256;

    sealed class Shown
    {
        public Vec3d At = new();
        public bool IsBark;
        public float Level;
    }

    readonly Dictionary<BlockEntityHeart, Dictionary<BarkFace, Shown>> hearts = [];
    readonly Dictionary<Figure, LoadedTexture> pictures = [];
    readonly Vec3f centre = new(), facing = new(), right = new(), tint = new();
    readonly Vec4f none = new();
    Vec4f guide = new();
    ICoreClientAPI capi = null!;
    MeshRef? quad;

    // under the chisel, -1 for none
    int dot = -1;
    IShaderProgram? program;

    // being carved, not yet known to the server
    public (BlockEntityHeart Heart, BarkFace Face, Figure Figure)? Carving { get; set; }

    public double RenderOrder => 0.46;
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
            api.Event.RegisterRenderer(this, EnumRenderStage.Opaque, "sylvaren-rune");
            api.Event.RegisterGameTickListener(_ => Look(), LookEvery);
            api.Event.RegisterGameTickListener(_ => Motes(), MoteEvery);
        };
    }

    public void Add(BlockEntityHeart heart) => hearts[heart] = [];

    public void Remove(BlockEntityHeart heart) => hearts.Remove(heart);

    public (BlockEntityHeart Heart, BarkFace Face)? BarkAt(BlockSelection? looked) => BlockEntityHeart.BarkAt(capi.World, looked, hearts.Keys);

    // from the middle of the face, 1 is as far as a dot
    public static (double X, double Y) OnFace(BlockSelection looked)
    {
        const double dot = RuneCut.Radius / RuneCut.Pixels;
        var (side, hit) = (looked.Face.Normali, looked.HitPosition);
        return (((hit.X - 0.5) * side.Z - (hit.Z - 0.5) * side.X) / dot, (hit.Y - 0.5) / dot);
    }

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-rune", program);
        return program.Compile();
    }

    void Look()
    {
        var eye = capi.World.Player.Entity.Pos;
        foreach (var (heart, shown) in hearts)
        {
            if (heart.Foot == null || heart.Pos.DistanceTo(eye.AsBlockPos) > Far + Grove.Reach(heart.Height)) continue;
            foreach (var gone in shown.Keys.Where(face => heart.Runes[face].IsEmpty).ToList()) shown.Remove(gone);
            foreach (var (face, place) in shown) Look(heart, face, place);
        }
    }

    // whether the bark is still there
    void Look(BlockEntityHeart heart, BarkFace face, Shown place)
    {
        place.At = heart.MiddleOf(face);
        place.IsBark = heart.IsBark(face);
    }

    Shown ShownOf(BlockEntityHeart heart, BarkFace face)
    {
        if (hearts[heart].TryGetValue(face, out var shown)) return shown;
        Look(heart, face, shown = new());
        return hearts[heart][face] = shown;
    }

    // what gives all it can lets go of a mote now and then
    void Motes()
    {
        foreach (var (heart, shown) in hearts)
            foreach (var (face, place) in shown)
            {
                if (!place.IsBark || place.Level < 0.99f || capi.World.Rand.Next(3) > 0 || place.At.DistanceTo(capi.World.Player.Entity.Pos.XYZ) > MotesWithin) continue;
                var side = face.Facing;
                var from = place.At.AddCopy(side.X * 0.06 - Math.Abs(side.Z) * 0.3, -0.3, side.Z * 0.06 - Math.Abs(side.X) * 0.3);
                capi.World.SpawnParticles(new SimpleParticleProperties(1, 1, ColorUtil.ToRgba(170, Shine(0), Shine(1), Shine(2)), from, from.AddCopy(Math.Abs(side.Z) * 0.6, 0.5, Math.Abs(side.X) * 0.6),
                    new Vec3f(side.X * 0.02f - 0.02f, 0.10f, side.Z * 0.02f - 0.02f), new Vec3f(side.X * 0.05f + 0.02f, 0.22f, side.Z * 0.05f + 0.02f), 2.6f, -0.003f, 0.08f, 0.14f, EnumParticleModel.Quad)
                {
                    VertexFlags = 90,
                    OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -65),
                });

                int Shine(int c) => (int)(110 + 130 * heart.Tint[c]);
            }
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (hearts.Count == 0 || program is not { Disposed: false }) return;
        // where a chisel would go
        var looked = capi.HideGuis || !CarveRune.HasTools(capi.World.Player) ? null : capi.World.Player.CurrentBlockSelection;
        var aimed = Carving is { } carving ? (carving.Heart, carving.Face) : BarkAt(looked);
        dot = looked != null && OnFace(looked) is var (x, y) ? Layout.DotOnRune(x, -y) ?? -1 : -1;
        // the game's own colour for voxels to work on
        ColorUtil.ToRGBAVec4f(capi.ColorPreset.GetColor("voxelColorGreen"), ref guide);
        bool drawing = false;
        foreach (var heart in hearts.Keys)
        {
            if (heart.Foot == null) continue;
            foreach (var rune in heart.Runes.All)
                if (aimed != (heart, rune.Face)) Draw(heart, rune.Face, rune.Figure, heart.Runes.LevelOf(rune, heart.Height), false, deltaTime, ref drawing);
            if (aimed is not var (tree, face) || tree != heart) continue;
            var known = heart.Runes.All.FirstOrDefault(rune => rune.Face == face);
            Draw(heart, face, Carving?.Figure ?? known.Figure, heart.Runes.LevelOf(known, heart.Height), !capi.HideGuis, deltaTime, ref drawing);
        }
        if (!drawing) return;
        program.Stop();
        capi.Render.GlEnableCullFace();
    }

    void Draw(BlockEntityHeart heart, BarkFace face, Figure figure, float level, bool isGuided, float deltaTime, ref bool drawing)
    {
        var shown = ShownOf(heart, face);
        shown.Level += Math.Clamp(level - shown.Level, -deltaTime / Wake, deltaTime / Wake);
        if (!shown.IsBark) return;
        var (render, eye) = (capi.Render, capi.World.Player.Entity.CameraPos);
        facing.Set(face.Facing.X, 0, face.Facing.Z);
        centre.Set((float)(shown.At.X - eye.X) + facing.X * Out, (float)(shown.At.Y - eye.Y), (float)(shown.At.Z - eye.Z) + facing.Z * Out);
        float far = centre.Length();
        if (far > Far || centre.Dot(facing) > 0) return;
        if (!drawing)
        {
            drawing = true;
            program!.Use();
            render.GlToggleBlend(true);
            render.GlDisableCullFace();
            program.UniformMatrix("projection", render.CurrentProjectionMatrix);
            program.UniformMatrix("view", render.CameraMatrixOriginf);
            program.Uniform("time", capi.InWorldEllapsedMilliseconds / 1000f);
        }
        program!.BindTexture2D("ink", PictureOf(figure).TextureId, 0);
        right.Set(facing.Z, 0, -facing.X);
        tint.Set(heart.Tint[0], heart.Tint[1], heart.Tint[2]);
        program.Uniform("centre", centre);
        program.Uniform("right", right);
        program.Uniform("facing", facing);
        program.Uniform("tint", tint);
        program.Uniform("level", shown.Level);
        program.Uniform("guide", isGuided ? guide : none);
        program.Uniform("aimed", dot);
        program.Uniform("fade", GameMath.Clamp((Far - far) / FadeOver, 0, 1));
        render.RenderMesh(quad);
    }

    LoadedTexture PictureOf(Figure figure)
    {
        if (pictures.TryGetValue(figure, out var known)) return known;
        if (pictures.Count >= MostPictures) Forget();
        var pixels = RuneCut.Of(figure).Select(isCut => (isCut ? 255 : 0) | 255 << 24).ToArray();
        var picture = new LoadedTexture(capi) { Width = RuneCut.Pixels, Height = RuneCut.Pixels };
        capi.Render.LoadOrUpdateTextureFromRgba(pixels, false, 0, ref picture);
        return pictures[figure] = picture;
    }

    void Forget()
    {
        foreach (var picture in pictures.Values) picture.Dispose();
        pictures.Clear();
    }

    public override void Dispose()
    {
        if (capi == null) return;
        capi.Event.ReloadShader -= Load;
        capi.Event.UnregisterRenderer(this, EnumRenderStage.Opaque);
        quad?.Dispose();
        program?.Dispose();
        Forget();
    }
}
