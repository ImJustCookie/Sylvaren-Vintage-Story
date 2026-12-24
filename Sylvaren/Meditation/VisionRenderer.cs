using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Book;
using Sylvaren.Core.Meditation;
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
    const int CardWidth = 84, CardHeight = 100, CardRune = 64;
    const float Small = 0.2f, Charged = 0.33f, Glide = 2.5f, Fade = 1.5f, Drain = 0.4f, Retry = 4f;
    const float Big = 1f, Settled = 0.45f, Showing = 4f;
    const double Reach = 0.45, Cone = 0.966;

    static readonly AssetLocation humSound = new("game:sounds/effect/translocate-idle"), chimeSound = new("game:sounds/voice/harp/5");

    sealed class Glow(string rune, Vec3d at)
    {
        public string Rune = rune;
        public Vec3d At = at.Clone(), To = at;
        public float Shown, Charge, Spin, Hover, Age = -1, Waited = -1;
        public bool Leaving;
        public float Phase = (float)Random.Shared.NextDouble() * GameMath.TWOPI;
        public bool Known => Age >= 0;
    }

    readonly ICoreClientAPI capi;
    readonly IClientNetworkChannel channel;
    readonly List<Glow> glows = [];
    readonly Dictionary<string, LoadedTexture> cards = [];
    readonly MeshRef cube, card;
    readonly LoadedTexture white;
    readonly PixelFont font;
    readonly Matrixf model = new();
    readonly float[] facing = new float[16];
    readonly Vec4f tint = new(), lit = new(1, 1, 1, 1);
    readonly Vec3f unlit = new(1, 1, 1);
    readonly SimpleParticleProperties burst = new(36, 48, ColorUtil.WhiteArgb, new Vec3d(), new Vec3d(0.3, 0.3, 0.3), new Vec3f(-1.2f, -0.6f, -1.2f), new Vec3f(1.2f, 1.6f, 1.2f), 1.2f, -0.03f, 0.15f, 0.35f)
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
        // a light block shading baked per face: north, east, south, west, up, down
        byte[] shade = [245, 235, 245, 235, 255, 220];
        for (int v = 0; v < 24; v++)
        {
            box.Rgba[v * 4] = box.Rgba[v * 4 + 1] = box.Rgba[v * 4 + 2] = shade[v / 4];
            box.Rgba[v * 4 + 3] = 255;
        }
        cube = capi.Render.UploadMesh(box);
        // uvs scale with the quad, so a unit quad stretched later keeps the card whole
        card = capi.Render.UploadMesh(QuadMeshUtil.GetCustomQuad(-0.5f, -0.5f, 0, 1, 1, 255, 255, 255, 255));
        white = new LoadedTexture(capi, 0, 1, 1);
        capi.Render.LoadOrUpdateTextureFromRgba([-1], false, 0, ref white);
        font = BookArt.Font(capi, "font-body");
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
        Moon(entity);
        var gazed = meditating ? Gazed(entity) : null;
        bool pending = false;
        foreach (var glow in glows)
        {
            if (!meditating) glow.Leaving = true;
            glow.At.Add((glow.To.X - glow.At.X) * step, (glow.To.Y - glow.At.Y) * step, (glow.To.Z - glow.At.Z) * step);
            glow.Shown = GameMath.Clamp(glow.Shown + (glow.Leaving ? -1 : 1) * deltaTime * Fade, 0, 1);
            glow.Hover = GameMath.Clamp(glow.Hover + (glow == gazed && glow.Known ? 2 : -2) * deltaTime, 0, 1);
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

    // the same ray as the game's own block selection: from the eyes, along the head's pitch and yaw
    Glow? Gazed(Entity entity)
    {
        var pos = entity.Pos;
        double eyeX = pos.X + entity.LocalEyePos.X, eyeY = pos.Y + entity.LocalEyePos.Y, eyeZ = pos.Z + entity.LocalEyePos.Z;
        double cos = Math.Cos(pos.Pitch), fx = -cos * Math.Sin(pos.Yaw), fy = Math.Sin(pos.Pitch), fz = -cos * Math.Cos(pos.Yaw), best = Cone;
        Glow? gazed = null;
        foreach (var glow in glows)
        {
            if (glow.Leaving) continue;
            double dx = glow.At.X - eyeX, dy = glow.At.Y - eyeY, dz = glow.At.Z - eyeZ;
            double square = dx * dx + dy * dy + dz * dz, along = dx * fx + dy * fy + dz * fz;
            if (along <= 0 || square - along * along > Reach * Reach) continue;
            double dot = along / Math.Sqrt(square);
            if (dot <= best) continue;
            (best, gazed) = (dot, glow);
        }
        return gazed;
    }

    // the sky draws the moon at infinity, so a point a few blocks off the circle would sit well below it
    void Moon(Entity entity)
    {
        var moon = capi.World.Calendar.MoonPosition;
        double length = Math.Sqrt(moon.X * moon.X + moon.Y * moon.Y + moon.Z * moon.Z);
        if (length <= 0) return;
        double away = Vision.MoonAway / length;
        var pos = entity.Pos;
        foreach (var glow in glows)
            if (glow.Rune == Vision.Moon)
                glow.To.Set(pos.X + entity.LocalEyePos.X + moon.X * away, pos.Y + entity.LocalEyePos.Y + moon.Y * away, pos.Z + entity.LocalEyePos.Z + moon.Z * away);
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
        capi.World.SpawnParticles(burst);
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
        // the night's ambient and fog would tint it, it should stay plain white
        prog.RgbaAmbientIn = unlit;
        prog.FogDensityIn = 0;
        prog.FogMinIn = 0;
        prog.Tex2D = white.TextureId;
        // solid, so it writes depth and its far faces stay hidden
        render.GLDepthMask(true);
        foreach (var glow in glows)
        {
            if (glow.Known) continue;
            float size = (Small + (Charged - Small) * glow.Charge) / 2, bob = 0.06f * MathF.Sin(time * 1.3f + glow.Phase);
            tint.Set(1, 1, 1, glow.Shown);
            prog.RgbaTint = tint;
            prog.ModelMatrix = model.Identity().Translate(glow.At.X - cam.X, glow.At.Y - cam.Y + bob, glow.At.Z - cam.Z)
                .RotateY(glow.Spin).RotateX(glow.Spin * 0.7f + glow.Phase).Scale(size, size, size).Values;
            render.RenderMesh(cube);
        }
        render.GLDepthMask(false);
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        foreach (var glow in glows)
        {
            if (!glow.Known || !cards.TryGetValue(glow.Rune, out var texture)) continue;
            float pop = 1 - MathF.Pow(1 - Math.Min(1, glow.Age * 3), 2);
            float size = (Settled + (Big - Settled) * GameMath.Clamp(Showing - glow.Age, 0, 1)) * pop;
            float far = (float)glow.At.DistanceTo(cam);
            // a looked-at card swells a little, more when far so it stays readable
            size += (Math.Max(size * 1.3f, far * 0.07f) - size) * glow.Hover * glow.Hover * (3 - 2 * glow.Hover);
            float bob = 0.06f * MathF.Sin(time * 1.3f + glow.Phase) + (size - Settled) * 0.5f;
            // negative height: cairo rows run down
            prog.ModelMatrix = Facing(view, glow.At, cam, size, -size * CardHeight / CardWidth, bob);
            tint.Set(glow.Shown, glow.Shown, glow.Shown, glow.Shown);
            prog.RgbaTint = tint;
            prog.Tex2D = texture.TextureId;
            render.RenderMesh(card);
        }
        prog.Stop();
        render.GlToggleBlend(true);
        render.GLDepthMask(true);
        render.GLDisableDepthTest();
    }

    // a quad facing the camera: view matrix rows 0 and 1 are its right and up
    float[] Facing(float[] view, Vec3d at, Vec3d cam, float width, float height, float lift)
    {
        for (int k = 0; k < 3; k++)
        {
            facing[k] = view[k * 4] * width;
            facing[4 + k] = view[k * 4 + 1] * height;
            facing[8 + k] = view[k * 4 + 2];
        }
        facing[12] = (float)(at.X - cam.X);
        facing[13] = (float)(at.Y - cam.Y) + lift;
        facing[14] = (float)(at.Z - cam.Z);
        return facing;
    }

    void CardOf(string rune, Figure figure)
    {
        if (!cards.ContainsKey(rune)) cards[rune] = Card(rune, figure);
    }

    // laid out like a rune in the book's list, in white
    LoadedTexture Card(string rune, Figure figure)
    {
        using var surface = new ImageSurface(Format.Argb32, CardWidth, CardHeight);
        using (var ctx = new Context(surface))
        {
            double centre = CardWidth / 2.0;
            ctx.Save();
            ctx.Translate(Math.Round(centre - CardRune / 2.0), 4);
            Ink.Pixelated(ctx, CardRune, 2, c =>
            {
                c.PushGroup();
                RunePainter.DrawRune(c, CardRune / 2.0, CardRune / 2.0, CardRune * 0.4, 0, figure, 3, RunePainter.PlaceSeed(0), LetterCircle.Bold);
                using var drawn = c.PopGroup();
                c.SetSourceRGBA(1, 1, 1, 1);
                c.Mask(drawn);
            });
            ctx.Restore();
            ctx.SetSourceRGBA(1, 1, 1, 0.95);
            font.Draw(ctx, rune, Math.Round((centre - font.Width(rune) / 2) / 2) * 2, CardRune + 10);
        }
        var texture = new LoadedTexture(capi);
        capi.Gui.LoadOrUpdateCairoTexture(surface, false, ref texture);
        return texture;
    }

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        cube.Dispose();
        card.Dispose();
        white.Dispose();
        font.Dispose();
        foreach (var texture in cards.Values) texture.Dispose();
        hum?.Stop();
        hum?.Dispose();
    }
}
