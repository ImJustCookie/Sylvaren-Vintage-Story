using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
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

    // blocks from the eye: your own arm is drawn over the world, the heart has to hide what is in it
    const float Reach = 0.85f;

    // a heart that comes with its name has had it for long
    const float Settle = 1;

    // how full the lamp looks, how long its wax has drifted, and its name being written
    sealed class Lamp
    {
        public float Full, Drift, Seen, Held;
        public Figure Name;
        public Vec2f Middle = new();
        public float[] Turns = new float[12 * 4];
    }

    readonly Dictionary<BlockEntityHeart, Lamp> hearts = [];
    readonly Vec3f centre = new(), right = new(), tint = new();
    readonly Vec2f arm = new();
    ICoreClientAPI capi = null!;
    Effect? effect;

    public double RenderOrder => 0.45;
    public int RenderRange => (int)Far;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        api.Event.BlockTexturesLoaded += () => effect = new(api, this, EnumRenderStage.Opaque, "sylvaren-heart");
    }

    public IEnumerable<BlockEntityHeart> Hearts => hearts.Keys;

    public void Add(BlockEntityHeart heart) => hearts[heart] = new() { Full = heart.Fullness, Drift = heart.Seed % 1000 };

    public void Remove(BlockEntityHeart heart) => hearts.Remove(heart);

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (hearts.Count == 0 || effect?.Program is not { } program) return;
        var render = capi.Render;
        var eye = capi.World.Player.Entity.CameraPos;
        var mine = Bonds.Of(capi.World.Player.Entity)?.Name;
        bool isArmOver = capi.World.Player.CameraMode == EnumCameraMode.FirstPerson && !capi.Settings.Bool["immersiveFpMode"];
        bool drawing = false;
        foreach (var (heart, lamp) in hearts)
        {
            float before = lamp.Held;
            Rouse(heart, lamp, deltaTime);
            bool isMine = !lamp.Name.IsEmpty && lamp.Name == mine;
            lamp.Full += (heart.Fullness - lamp.Full) * Math.Min(1, deltaTime * CatchUp);
            lamp.Drift += deltaTime * (Slowest + (1 - Slowest) * lamp.Full);
            var face = heart.Side.Normalf;
            right.Set(face.Z, 0, -face.X);
            // an even heart is up and right of its block
            float aside = heart.Width % 2 == 0 ? 0.5f : 0;
            centre.Set((float)(heart.Pos.X + 0.5 - eye.X) + face.X * Out + right.X * aside, (float)(heart.Pos.InternalY + 0.5 - eye.Y) + aside, (float)(heart.Pos.Z + 0.5 - eye.Z) + face.Z * Out + right.Z * aside);
            if (isMine && before < Pact.ArmIsIn && lamp.Held >= Pact.ArmIsIn && lamp.Held < Pact.ArmIsOut) capi.ModLoader.GetModSystem<Gift>().Begin(new(eye.X + centre.X, eye.Y + centre.Y, eye.Z + centre.Z), heart.Tint, lamp.Held);
            float far = centre.Length();
            if (far > Far || centre.Dot(face) > 0) continue;
            if (!drawing)
            {
                drawing = true;
                effect.BeginInWorld(program, true);
                program.Uniform("time", capi.InWorldEllapsedMilliseconds / 1000f);
            }
            tint.Set(heart.Tint[0], heart.Tint[1], heart.Tint[2]);
            program.Uniform("centre", centre);
            program.Uniform("right", right);
            program.Uniform("facing", face);
            // the offset of the game's own hands
            (arm.X, arm.Y) = (isMine && isArmOver && lamp.Held < Pact.ArmIsOut ? Reach : 0, -0.3f - Math.Max(0, capi.Settings.Int["fieldOfView"] / 90f - 1) / 2);
            program.Uniform("arm", arm);
            program.Uniform("size", holes[heart.Width - 1]);
            program.Uniform("tint", tint);
            program.Uniform("full", lamp.Full);
            program.Uniform("drift", lamp.Drift);
            program.Uniform("strokes", (int)lamp.Name.Strokes);
            program.Uniform("marks", (int)lamp.Name.Marks);
            program.Uniform("middle", lamp.Middle);
            program.Uniform("written", Pact.ShareOfNameWritten(lamp.Held));
            program.Uniform("pulse", heart.Name.IsEmpty ? 0f : Pact.PulseUnderHand(lamp.Held));
            program.Uniforms4("turns", 12, lamp.Turns);
            program.Uniform("fade", GameMath.Clamp((Far - far) / FadeOver, 0, 1));
            render.RenderMesh(effect.Mesh);
        }
        if (!drawing) return;
        program.Stop();
        render.GlEnableCullFace();
    }

    // a free tree has no name; one that is lost goes the way it came
    static void Rouse(BlockEntityHeart heart, Lamp lamp, float deltaTime)
    {
        lamp.Seen += deltaTime;
        if (heart.Name.IsEmpty)
        {
            lamp.Held = Math.Min(lamp.Held, Pact.NameIsGiven) - deltaTime;
            if (lamp.Held <= Pact.ArmIsIn) lamp.Name = default;
            return;
        }
        if (lamp.Name != heart.Name) Learn(lamp, heart.Name);
        if (lamp.Seen < Settle) lamp.Held = Pact.Seconds;
        lamp.Held += deltaTime;
    }

    static void Learn(Lamp lamp, Figure name)
    {
        var (x, y) = TrueName.CentreOfWhatIsDrawn(name);
        (lamp.Name, lamp.Held, lamp.Middle) = (name, 0, new((float)x, (float)y));
        var strokes = TrueName.StrokesInWritingOrder(name);
        for (int n = 0; n < strokes.Count; n++)
        {
            int at = Figure.StrokeIndex(strokes[n].From, strokes[n].To)!.Value;
            // when it starts, how long it takes, and whether it goes the other way
            (lamp.Turns[at * 4], lamp.Turns[at * 4 + 1], lamp.Turns[at * 4 + 2]) = ((float)n / strokes.Count, 1f / strokes.Count, Figure.StrokeEnds(at).A == strokes[n].From ? 0 : 1);
        }
    }

    public override void Dispose() => effect?.Dispose();
}
