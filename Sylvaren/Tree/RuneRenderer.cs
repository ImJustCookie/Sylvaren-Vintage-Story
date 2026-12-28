using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

// the places around the hearts that can be carved, and the runes in them
public class RuneRenderer : ModSystem, IRenderer
{
    const float Far = 48, FadeOver = 8, MotesWithin = 24;

    // just in front of the bark
    const float Out = 0.004f;

    // seconds for a rune to light up
    const float Wake = 1.5f;

    const int LookEvery = 500, MoteEvery = 900, MostPictures = 64;

    sealed class Shown
    {
        public Vec3d At = new();
        public Vec4f Light = new();
        public bool IsBark;
        public float Level;
    }

    readonly Dictionary<BlockEntityHeart, List<Shown>> hearts = [];
    readonly Dictionary<Figure, LoadedTexture> pictures = [];
    readonly Vec3f centre = new(), right = new(), tint = new(), lit = new();
    ICoreClientAPI capi = null!;
    MeshRef? quad;
    IShaderProgram? program;

    // being carved, not yet known to the server
    public (BlockEntityHeart Heart, int Place, Figure Figure)? Carving { get; set; }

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

    // the place under a point of the bark, and where in it: 1 is as far as a dot is from the middle
    public (BlockEntityHeart Heart, int Place, double X, double Y)? PlaceAt(BlockSelection? looked)
    {
        if (looked == null) return null;
        var at = looked.Position.ToVec3d().Add(looked.HitPosition);
        foreach (var heart in hearts.Keys)
        {
            if (looked.Face != heart.Side || heart.Foot == null) continue;
            for (int i = 0; i < heart.Runes.Places.Count; i++)
            {
                var place = heart.Runes.Places[i];
                var from = at.SubCopy(heart.PlaceOf(place));
                var side = heart.Side.Normali;
                double x = from.X * side.Z - from.Z * side.X, half = place.Size / 2.0, ahead = from.X * side.X + from.Z * side.Z;
                if (Math.Abs(ahead) > 0.1 || Math.Abs(x) > half || Math.Abs(from.Y) > half) continue;
                double dot = half * RuneCut.Radius / (RuneCut.Pixels / 2.0);
                return (heart, i, x / dot, from.Y / dot);
            }
        }
        return null;
    }

    bool Load()
    {
        program = capi.Shader.NewShaderProgram();
        program.AssetDomain = "sylvaren";
        capi.Shader.RegisterFileShaderProgram("sylvaren-rune", program);
        return program.Compile();
    }

    // the light on the bark, and whether it is still there
    void Look()
    {
        var eye = capi.World.Player.Entity.Pos;
        foreach (var (heart, shown) in hearts)
        {
            if (heart.Foot == null || heart.Pos.DistanceTo(eye.AsBlockPos) > Far + 8) continue;
            while (shown.Count < heart.Runes.Places.Count) shown.Add(new());
            for (int i = 0; i < heart.Runes.Places.Count; i++)
            {
                var place = shown[i];
                place.At = heart.PlaceOf(heart.Runes.Places[i]);
                var front = place.At.AddCopy(heart.Side.Normalf.X * 0.5, 0, heart.Side.Normalf.Z * 0.5).AsBlockPos;
                place.IsBark = capi.World.BlockAccessor.GetBlock(front.AddCopy(heart.Side.Opposite)) is BlockAethornWood;
                place.Light = capi.World.BlockAccessor.GetLightRGBs(front);
            }
        }
    }

    // what gives all it can lets go of a mote now and then
    void Motes()
    {
        foreach (var (heart, shown) in hearts)
            for (int i = 0; i < shown.Count; i++)
            {
                if (!shown[i].IsBark || shown[i].Level < 0.99f || capi.World.Rand.Next(3) > 0 || shown[i].At.DistanceTo(capi.World.Player.Entity.Pos.XYZ) > MotesWithin) continue;
                var side = heart.Side.Normalf;
                var from = shown[i].At.AddCopy(side.X * 0.06 - Math.Abs(side.Z) * 0.3, -0.3, side.Z * 0.06 - Math.Abs(side.X) * 0.3);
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
        var render = capi.Render;
        var eye = capi.World.Player.Entity.CameraPos;
        var sky = render.AmbientColor;
        bool drawing = false;
        var aimed = CarveRune.HasTools(capi.World.Player) ? PlaceAt(capi.World.Player.CurrentBlockSelection) : null;
        foreach (var (heart, places) in hearts)
        {
            var face = heart.Side.Normalf;
            for (int i = 0; i < places.Count && i < heart.Runes.Places.Count; i++)
            {
                var shown = places[i];
                if (!shown.IsBark) continue;
                float level = heart.Runes.LevelAt(i, heart.Height);
                shown.Level += Math.Clamp(level - shown.Level, -deltaTime / Wake, deltaTime / Wake);
                var figure = Carving is { } carving && carving.Heart == heart && carving.Place == i ? carving.Figure : heart.Runes[i];
                bool isAimed = aimed is { } at && at.Heart == heart && at.Place == i;
                if (figure.IsEmpty && !isAimed) continue;
                centre.Set((float)(shown.At.X - eye.X) + face.X * Out, (float)(shown.At.Y - eye.Y), (float)(shown.At.Z - eye.Z) + face.Z * Out);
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
                program.BindTexture2D("ink", PictureOf(figure).TextureId, 0);
                right.Set(face.Z, 0, -face.X);
                tint.Set(heart.Tint[0], heart.Tint[1], heart.Tint[2]);
                var light = shown.Light;
                lit.Set(Math.Max(light.R, sky.R * light.A), Math.Max(light.G, sky.G * light.A), Math.Max(light.B, sky.B * light.A));
                program.Uniform("centre", centre);
                program.Uniform("right", right);
                program.Uniform("facing", face);
                program.Uniform("size", heart.Runes.Places[i].Size / 2f);
                program.Uniform("tint", tint);
                program.Uniform("lit", lit);
                program.Uniform("level", shown.Level);
                program.Uniform("guides", isAimed ? 1f : 0f);
                program.Uniform("fade", GameMath.Clamp((Far - far) / FadeOver, 0, 1));
                render.RenderMesh(quad);
            }
        }
        if (!drawing) return;
        program.Stop();
        render.GlEnableCullFace();
        render.GlToggleBlend(true);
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
