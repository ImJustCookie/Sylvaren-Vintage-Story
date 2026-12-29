using Sylvaren.Book;
using Sylvaren.Core;
using Sylvaren.Core.Meditation;
using Sylvaren.Core.Runes;
using Sylvaren.Ritual;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace Sylvaren.Meditation;

public sealed class VisionRenderer : IRenderer
{
    const float Small = 0.2f, Charged = 0.33f, Glide = 2.5f, Fade = 1.5f, Drain = 0.4f, Retry = 4f;
    const float Big = 1f, Settled = 0.45f, Showing = 4f;
    const double Reach = 0.45, Cone = 0.966;

    static readonly AssetLocation chimeSound = new("game:sounds/voice/harp/5");

    sealed class Glow(string rune, Vec3d at)
    {
        public string Rune = rune;
        public Vec3d At = at.Clone(), To = at;
        public float Shown, Charge, Spin, Hover, Age = -1, Waited = -1;
        public bool Leaving;
        public float Phase = (float)Random.Shared.NextDouble() * GameMath.TWOPI;
        public bool Known => Age >= 0;
        public bool IsWaiting => Waited >= 0;
        public float BobAt(float time) => 0.06f * MathF.Sin(time * 1.3f + Phase);
    }

    readonly ICoreClientAPI capi;
    readonly IClientNetworkChannel channel;
    readonly List<Glow> glows = [];
    readonly VisionCards cards;
    readonly VisionHum hum;
    readonly MeshRef cube, card;
    readonly LoadedTexture white;
    readonly Matrixf model = new();
    readonly float[] facing = new float[16];
    readonly Vec4f tint = new(), lit = new(1, 1, 1, 1);
    readonly Vec3f unlit = new(1, 1, 1);
    readonly SimpleParticleProperties burst = new(36, 48, ColorUtil.WhiteArgb, new Vec3d(), new Vec3d(0.3, 0.3, 0.3), new Vec3f(-1.2f, -0.6f, -1.2f), new Vec3f(1.2f, 1.6f, 1.2f), 1.2f, -0.03f, 0.15f, 0.35f)
    {
        VertexFlags = 255,
        OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -200),
    };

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
        (cards, hum) = (new(capi), new(capi));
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
                cards.Draw(point.Rune, figure);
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
        foreach (var glow in glows)
        {
            if (!meditating) glow.Leaving = true;
            glow.At.Add((glow.To.X - glow.At.X) * step, (glow.To.Y - glow.At.Y) * step, (glow.To.Z - glow.At.Z) * step);
            glow.Shown = GameMath.Clamp(glow.Shown + (glow.Leaving ? -1 : 1) * deltaTime * Fade, 0, 1);
            glow.Hover = GameMath.Clamp(glow.Hover + (glow == gazed && glow.Known ? 2 : -2) * deltaTime, 0, 1);
            if (glow.Known) glow.Age += deltaTime;
            else if (glow.IsWaiting) GiveUpWaiting(glow, deltaTime);
            else if (glow == gazed) ChargeByGaze(glow, deltaTime / reveal);
            else glow.Charge = Math.Max(0, glow.Charge - deltaTime * Drain / reveal);
            glow.Spin += deltaTime * (0.5f + 4 * glow.Charge * glow.Charge);
        }
        RevealWhatTheServerGave(entity);
        hum.RiseTo(gazed is { Known: false } ? gazed.Charge : 0, deltaTime);
        glows.RemoveAll(static g => g.Leaving && g.Shown <= 0);
        if (glows.Count == 0) return;
        Render(cam, view, capi.World.ElapsedMilliseconds / 1000f);
    }

    static void GiveUpWaiting(Glow glow, float deltaTime)
    {
        if ((glow.Waited += deltaTime) > Retry) (glow.Waited, glow.Charge) = (-1, 0.8f);
    }

    void ChargeByGaze(Glow glow, float charge)
    {
        glow.Charge = Math.Min(1, glow.Charge + charge);
        if (glow.Charge < 1) return;
        channel.SendPacket(new RevealRune { Rune = glow.Rune });
        glow.Waited = 0;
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

    void RevealWhatTheServerGave(Entity entity)
    {
        if (!glows.Exists(static glow => glow.IsWaiting)) return;
        var book = SpellBook.Of(entity);
        foreach (var glow in glows)
            if (glow.IsWaiting && SpellBook.FigureOf(book, glow.Rune) is { } figure)
            {
                Reveal(glow, figure);
                return;
            }
    }

    void Reveal(Glow revealed, Figure figure)
    {
        cards.Draw(revealed.Rune, figure);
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

    void Render(Vec3d cam, float[] view, float time)
    {
        var render = capi.Render;
        render.GLEnableDepthTest();
        render.GlDisableCullFace();
        render.GlToggleBlend(true);
        var prog = PlainWhiteShader(cam, view);
        render.GLDepthMask(true);
        RenderCubes(prog, cam, time);
        render.GLDepthMask(false);
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        RenderCards(prog, cam, view, time);
        prog.Stop();
        render.GlToggleBlend(true);
        render.GLDepthMask(true);
        render.GLDisableDepthTest();
    }

    IStandardShaderProgram PlainWhiteShader(Vec3d cam, float[] view)
    {
        var prog = capi.Render.PreparedStandardShader((int)cam.X, (int)cam.Y, (int)cam.Z);
        prog.ViewMatrix = view;
        prog.ProjectionMatrix = capi.Render.CurrentProjectionMatrix;
        prog.RgbaLightIn = lit;
        prog.NormalShaded = 0;
        prog.ExtraGodray = 0;
        prog.SsaoAttn = 0;
        prog.OverlayOpacity = 0;
        prog.AlphaTest = 0.01f;
        prog.RgbaAmbientIn = unlit;
        prog.FogDensityIn = 0;
        prog.FogMinIn = 0;
        prog.Tex2D = white.TextureId;
        return prog;
    }

    void RenderCubes(IStandardShaderProgram prog, Vec3d cam, float time)
    {
        foreach (var glow in glows)
        {
            if (glow.Known) continue;
            float size = (Small + (Charged - Small) * glow.Charge) / 2;
            tint.Set(1, 1, 1, glow.Shown);
            prog.RgbaTint = tint;
            prog.ModelMatrix = model.Identity().Translate(glow.At.X - cam.X, glow.At.Y - cam.Y + glow.BobAt(time), glow.At.Z - cam.Z)
                .RotateY(glow.Spin).RotateX(glow.Spin * 0.7f + glow.Phase).Scale(size, size, size).Values;
            capi.Render.RenderMesh(cube);
        }
    }

    void RenderCards(IStandardShaderProgram prog, Vec3d cam, float[] view, float time)
    {
        foreach (var glow in glows)
        {
            if (!glow.Known || cards.Of(glow.Rune) is not { } texture) continue;
            float size = SizeOfCard(glow, (float)glow.At.DistanceTo(cam)), lift = glow.BobAt(time) + (size - Settled) * 0.5f;
            // negative height: cairo rows run down
            prog.ModelMatrix = Facing(view, glow.At, cam, size, -size * VisionCards.Height / VisionCards.Width, lift);
            tint.Set(glow.Shown, glow.Shown, glow.Shown, glow.Shown);
            prog.RgbaTint = tint;
            prog.Tex2D = texture.TextureId;
            capi.Render.RenderMesh(card);
        }
    }

    static float SizeOfCard(Glow glow, float far)
    {
        float pop = 1 - MathF.Pow(1 - Math.Min(1, glow.Age * 3), 2);
        float size = (Settled + (Big - Settled) * GameMath.Clamp(Showing - glow.Age, 0, 1)) * pop, readable = Math.Max(size * 1.3f, far * 0.07f);
        return size + (readable - size) * Curve.Ease(glow.Hover);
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

    public void Dispose()
    {
        capi.Event.UnregisterRenderer(this, EnumRenderStage.AfterFinalComposition);
        cube.Dispose();
        card.Dispose();
        white.Dispose();
        cards.Dispose();
        hum.Dispose();
    }
}
