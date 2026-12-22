using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Book;
using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;
using Sylvaren.Ritual;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Sylvaren.Meditation;

public sealed class VisionRenderer : IRenderer
{
    const int Texels = 32, CardWidth = 128, CardHeight = 160;
    const float Small = 0.2f, Charged = 0.33f, Glide = 2.5f, Fade = 1.5f, Drain = 0.4f, Retry = 4f;
    const float Big = 1f, Settled = 0.45f, Showing = 4f;
    const double Reach = 0.45, Cone = 0.966;

    static readonly AssetLocation humSound = new("game:sounds/effect/translocate-idle"), chimeSound = new("game:sounds/voice/harp/5");
    static readonly int[] tints = [.. Enumerable.Range(0, 6).Select(i => Rainbow(i * GameMath.TWOPI / 6)).Select(c => ColorUtil.ToRgba(255, c.Item1, c.Item2, c.Item3))];

    sealed class Glow(string rune, Vec3d at)
    {
        public string Rune = rune;
        public Vec3d At = at.Clone(), To = at;
        public float Shown, Charge, Spin, Age = -1, Waited = -1;
        public bool Leaving;
        public float Phase = (float)Random.Shared.NextDouble() * GameMath.TWOPI;
        public bool Known => Age >= 0;
    }

    readonly ICoreClientAPI capi;
    readonly IClientNetworkChannel channel;
    readonly List<Glow> glows = [];
    readonly Dictionary<string, LoadedTexture> cards = [];
    readonly MeshRef cube, card;
    readonly LoadedTexture glass;
    readonly Matrixf model = new();
    readonly float[] facing = new float[16];
    readonly Vec4f tint = new(), lit = new(1, 1, 1, 1);
    readonly SimpleParticleProperties burst = new(6, 8, 0, new Vec3d(), new Vec3d(0.3, 0.3, 0.3), new Vec3f(-1.2f, -0.6f, -1.2f), new Vec3f(1.2f, 1.6f, 1.2f), 1.2f, -0.03f, 0.15f, 0.35f)
    {
        VertexFlags = 255,
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -200),
    };
    ILoadedSound? hum;
    float humLevel;

    public double RenderOrder => 0.9;
    public int RenderRange => 64;

    public VisionRenderer(ICoreClientAPI capi)
    {
        this.capi = capi;
        channel = capi.Network.GetChannel(SylvarenModSystem.Channel);
        var box = CubeMeshUtil.GetCube();
        Array.Fill(box.Rgba, (byte)255);
        cube = capi.Render.UploadMesh(box);
        float ratio = (float)CardHeight / CardWidth;
        card = capi.Render.UploadMesh(QuadMeshUtil.GetCustomQuad(-0.5f, -ratio / 2, 0, 1, ratio, 255, 255, 255, 255));
        glass = Glass();
        facing[15] = 1;
        capi.Event.RegisterRenderer(this, EnumRenderStage.AfterFinalComposition, "sylvaren-vision");
    }

    public void Show(Sight sight)
    {
        var book = SpellBook.Of(capi.World.Player.Entity);
        foreach (var glow in glows) glow.Leaving = true;
        foreach (var point in sight.Points())
        {
            var to = new Vec3d(point.At.X, point.At.Y, point.At.Z);
            var same = glows.Where(g => g.Leaving && g.Rune == point.Rune).MinBy(g => g.To.SquareDistanceTo(to));
            if (same != null)
            {
                (same.Leaving, same.To) = (false, to);
                continue;
            }
            var glow = new Glow(point.Rune, to);
            if (SpellBook.FigureOf(book, point.Rune) is { } figure)
            {
                CardOf(point.Rune, figure);
                glow.Age = Showing + 1;
            }
            glows.Add(glow);
        }
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (glows.Count == 0) return;
        var entity = capi.World.Player.Entity;
        var cam = entity.CameraPos;
        var view = capi.Render.CameraMatrixOriginf;
        bool meditating = entity.WatchedAttributes.GetBool(Focus.Attribute);
        float reveal = (float)SylvarenConfig.RevealSecondsOf(capi.World);
        float step = Math.Min(1, deltaTime * Glide);
        var gazed = meditating ? Gazed(cam, view) : null;
        bool pending = false;
        foreach (var glow in glows)
        {
            if (!meditating) glow.Leaving = true;
            glow.At.Add((glow.To.X - glow.At.X) * step, (glow.To.Y - glow.At.Y) * step, (glow.To.Z - glow.At.Z) * step);
            glow.Shown = GameMath.Clamp(glow.Shown + (glow.Leaving ? -1 : 1) * deltaTime * Fade, 0, 1);
            if (glow.Known) glow.Age += deltaTime;
            else if (glow.Waited >= 0)
            {
                pending = true;
                if ((glow.Waited += deltaTime) > Retry) (glow.Waited, glow.Charge) = (-1, 0.8f);
            }
            else if (glow == gazed)
            {
                glow.Charge = Math.Min(1, glow.Charge + deltaTime / reveal);
                if (glow.Charge >= 1)
                {
                    channel.SendPacket(new RevealRune { Rune = glow.Rune });
                    glow.Waited = 0;
                }
            }
            else glow.Charge = Math.Max(0, glow.Charge - deltaTime * Drain / reveal);
            glow.Spin += deltaTime * (0.5f + 4 * glow.Charge * glow.Charge);
        }
        if (pending) Check(entity);
        Hum(gazed is { Known: false } ? gazed.Charge : 0, deltaTime);
        glows.RemoveAll(static g => g.Leaving && g.Shown <= 0);
        if (glows.Count == 0) return;
        Render(cam, view, capi.World.ElapsedMilliseconds / 1000f);
    }

    // most centred cube in a small cone, and close to the line of sight so far cubes need a finer aim
    Glow? Gazed(Vec3d cam, float[] view)
    {
        double fx = -view[2], fy = -view[6], fz = -view[10], best = Cone;
        Glow? gazed = null;
        foreach (var glow in glows)
        {
            if (glow.Leaving || glow.Known) continue;
            double dx = glow.At.X - cam.X, dy = glow.At.Y - cam.Y, dz = glow.At.Z - cam.Z;
            double square = dx * dx + dy * dy + dz * dz, along = dx * fx + dy * fy + dz * fz;
            if (along <= 0 || square - along * along > Reach * Reach) continue;
            double dot = along / Math.Sqrt(square);
            if (dot <= best) continue;
            (best, gazed) = (dot, glow);
        }
        return gazed;
    }

    void Check(Entity entity)
    {
        var book = SpellBook.Of(entity);
        foreach (var glow in glows)
            if (glow.Waited >= 0 && SpellBook.FigureOf(book, glow.Rune) is { } figure)
            {
                Reveal(glow, figure);
                return;
            }
    }

    void Reveal(Glow revealed, Figure figure)
    {
        CardOf(revealed.Rune, figure);
        foreach (var glow in glows)
        {
            if (glow.Rune != revealed.Rune || glow.Known) continue;
            if (!glow.Leaving) Burst(glow.At);
            (glow.Age, glow.Waited) = (0, -1);
        }
        capi.World.PlaySoundAt(chimeSound, revealed.At.X, revealed.At.Y, revealed.At.Z, null, false, 16, 0.5f);
    }

    void Burst(Vec3d at)
    {
        burst.MinPos.Set(at.X - 0.15, at.Y - 0.15, at.Z - 0.15);
        foreach (int colour in tints)
        {
            burst.Color = colour;
            capi.World.SpawnParticles(burst);
        }
    }

    void Hum(float level, float dt)
    {
        humLevel += Math.Clamp(level - humLevel, -dt * 4, dt * 4);
        if (humLevel <= 0.01f)
        {
            if (hum is { IsPlaying: true }) hum.Stop();
            return;
        }
        hum ??= capi.World.LoadSound(new SoundParams(humSound) { ShouldLoop = true, DisposeOnFinish = false, RelativePosition = true, Position = new Vec3f(), Volume = 0 });
        if (hum == null) return;
        if (!hum.IsPlaying) hum.Start();
        hum.SetVolume(0.3f * humLevel);
        hum.SetPitch(0.7f + 0.8f * humLevel);
    }

    void Render(Vec3d cam, float[] view, float time)
    {
        var render = capi.Render;
        render.GLEnableDepthTest();
        render.GLDepthMask(false);
        render.GlDisableCullFace();
        render.GlToggleBlend(true);
        var prog = render.PreparedStandardShader((int)cam.X, (int)cam.Y, (int)cam.Z);
        prog.ViewMatrix = view;
        prog.ProjectionMatrix = render.CurrentProjectionMatrix;
        prog.RgbaLightIn = lit;
        prog.NormalShaded = 0;
        prog.ExtraGodray = 0;
        prog.SsaoAttn = 0;
        prog.OverlayOpacity = 0;
        prog.AlphaTest = 0.01f;
        prog.Tex2D = glass.TextureId;
        foreach (var glow in glows)
        {
            if (glow.Known) continue;
            float size = (Small + (Charged - Small) * glow.Charge) / 2, bob = 0.06f * MathF.Sin(time * 1.3f + glow.Phase);
            float hue = time * 0.8f + glow.Phase, sway = 0.12f + 0.3f * glow.Charge;
            tint.Set(1 - sway * Wave(hue), 1 - sway * Wave(hue + 2.1f), 1 - sway * Wave(hue + 4.2f), glow.Shown * (0.7f + 0.3f * glow.Charge));
            prog.RgbaTint = tint;
            prog.ModelMatrix = model.Identity().Translate(glow.At.X - cam.X, glow.At.Y - cam.Y + bob, glow.At.Z - cam.Z)
                .RotateY(glow.Spin).RotateX(glow.Spin * 0.7f + glow.Phase).Scale(size, size, size).Values;
            render.RenderMesh(cube);
        }
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        foreach (var glow in glows)
        {
            if (!glow.Known || !cards.TryGetValue(glow.Rune, out var texture)) continue;
            float pop = 1 - MathF.Pow(1 - Math.Min(1, glow.Age * 3), 2);
            float size = (Settled + (Big - Settled) * GameMath.Clamp(Showing - glow.Age, 0, 1)) * pop;
            float bob = 0.06f * MathF.Sin(time * 1.3f + glow.Phase) + (size - Settled) * 0.5f;
            // facing the camera: view matrix rows 0 and 1 are its right and up
            for (int k = 0; k < 3; k++)
            {
                facing[k] = view[k * 4] * size;
                facing[4 + k] = view[k * 4 + 1] * size;
                facing[8 + k] = view[k * 4 + 2];
            }
            facing[12] = (float)(glow.At.X - cam.X);
            facing[13] = (float)(glow.At.Y - cam.Y) + bob;
            facing[14] = (float)(glow.At.Z - cam.Z);
            tint.Set(glow.Shown, glow.Shown, glow.Shown, glow.Shown);
            prog.RgbaTint = tint;
            prog.Tex2D = texture.TextureId;
            prog.ModelMatrix = facing;
            render.RenderMesh(card);
        }
        prog.Stop();
        render.GlToggleBlend(true);
        render.GLDepthMask(true);
        render.GLDisableDepthTest();
    }

    void CardOf(string rune, Figure figure)
    {
        if (!cards.ContainsKey(rune)) cards[rune] = Card(rune, figure);
    }

    LoadedTexture Card(string rune, Figure figure)
    {
        using var surface = new ImageSurface(Format.Argb32, CardWidth, CardHeight);
        using (var ctx = new Context(surface))
        {
            double r = CardWidth * 0.32, centre = CardWidth / 2.0;
            ctx.PushGroup();
            RunePainter.DrawRune(ctx, centre, centre, r, 0, figure, r * 0.25, 1, LetterCircle.Guides);
            ctx.PopGroupToSource();
            ctx.PaintWithAlpha(0.2);
            RunePainter.DrawRune(ctx, centre, centre, r, 0, figure, r * 0.07 * Ink.Weight, 1, LetterCircle.Guides);
            ctx.SelectFontFace(GuiStyle.StandardFontName, FontSlant.Normal, FontWeight.Normal);
            ctx.SetFontSize(24);
            var text = ctx.TextExtents(rune);
            ctx.MoveTo(centre - text.Width / 2 - text.XBearing, CardHeight - 10);
            ctx.SetSourceRGBA(1, 1, 1, 0.95);
            ctx.ShowText(rune);
        }
        var texture = new LoadedTexture(capi);
        capi.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        return texture;
    }

    static float Wave(float angle) => 0.5f + 0.5f * MathF.Cos(angle);

    // a face: clear glass, a bright rim catching colours
    LoadedTexture Glass()
    {
        var pixels = new int[Texels * Texels];
        for (int y = 0; y < Texels; y++)
            for (int x = 0; x < Texels; x++)
            {
                double dx = (x + 0.5) / Texels * 2 - 1, dy = (y + 0.5) / Texels * 2 - 1;
                double edge = Math.Max(Math.Abs(dx), Math.Abs(dy)), rim = GameMath.Clamp((edge - 0.78) / 0.1, 0, 1);
                var (r, g, b) = Rainbow(Math.Atan2(dy, dx));
                double alpha = 0.16 + 0.3 * Math.Pow(edge, 6) + 0.6 * rim;
                pixels[y * Texels + x] = ColorUtil.ToRgba((int)(255 * Math.Min(1, alpha)), Mix(255, r, rim), Mix(255, g, rim), Mix(255, b, rim));
            }
        var texture = new LoadedTexture(capi, 0, Texels, Texels);
        capi.Render.LoadOrUpdateTextureFromRgba(pixels, true, 0, ref texture);
        return texture;
    }

    static int Mix(int a, int b, double t) => (int)(a + (b - a) * t);

    // pale, so the rim reads as white catching colours
    static (int, int, int) Rainbow(double angle) =>
        (Pale(angle), Pale(angle + GameMath.TWOPI / 3), Pale(angle + 2 * GameMath.TWOPI / 3));

    static int Pale(double angle) => (int)(255 * (0.7 + 0.3 * Math.Cos(angle)));

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        cube.Dispose();
        card.Dispose();
        glass.Dispose();
        foreach (var texture in cards.Values) texture.Dispose();
        hum?.Stop();
        hum?.Dispose();
    }
}
