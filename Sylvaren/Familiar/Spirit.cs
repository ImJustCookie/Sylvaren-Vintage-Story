using Sylvaren.Core.Circles;
using Sylvaren.Tree;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Spirit
{
    public byte[]? Light { get; private init; }
    public bool PutOutByWater { get; private init; }
    public float OnLand { get; private init; } = 1;
    public float InRain { get; private init; } = 1;
    public float InWater { get; private init; } = 1;
    public float Spread { get; private init; } = 1;
    public int[] PrintHot { get; private init; } = [255, 255, 255];
    public int[] PrintCold { get; private init; } = [0, 0, 0];
    public float PrintOpacity { get; private init; } = 0.6f;
    public AssetLocation? Idle { get; private init; }
    public AssetLocation? Enter { get; private init; }
    public AssetLocation? Wet { get; private init; }
    public AssetLocation? Rain { get; private init; }
    public AssetLocation? Die { get; private init; }
    const int StrongestTint = 2;

    JsonObject motes = null!;
    float[]? tint;
    HashSet<string> waters = [];

    public static Spirit From(JsonObject json, Entity wearer) => From(json, Summon.ColourOn(wearer) is { } colour ? BlockHeart.TintOf(wearer.World, colour) : null);

    static Spirit From(JsonObject json, float[]? tint) => new()
    {
        Light = json["lightHsv"].AsArray<byte>() is { Length: 3 } light ? Tinted(light, tint) : null,
        PutOutByWater = json["doused"].AsBool(),
        OnLand = json["motes"]["onLand"].AsFloat(1),
        InRain = json["motes"]["inRain"].AsFloat(1),
        InWater = json["motes"]["inWater"].AsFloat(1),
        Spread = json["motes"]["spread"].AsFloat(1),
        PrintHot = tint != null ? Rgb(tint, Ember.Warm) : Rgb(json["prints"]["hot"], [255, 255, 255]),
        PrintCold = tint != null ? Rgb(tint, Ember.Cold - 0.01) : Rgb(json["prints"]["cold"], [0, 0, 0]),
        PrintOpacity = json["prints"]["opacity"].AsFloat(0.6f),
        Idle = Sound(json, "idle"),
        Enter = Sound(json, "enter"),
        Wet = Sound(json, "wet"),
        Rain = Sound(json, "rain"),
        Die = Sound(json, "die"),
        motes = json["motes"],
        tint = tint,
        waters = [.. (json["waters"].AsArray<string>() ?? []).OfType<string>()],
    };

    public static Spirit? Of(Entity carrier, string form) =>
        Summon.TypeOf(carrier.World, form)?.Client?.BehaviorsAsJsonObj
            ?.FirstOrDefault(b => b["code"].AsString() == "sylvaren.spirit") is { } json ? From(json, carrier) : null;

    public bool InWaterAt(IWorldAccessor world, BlockPos pos) =>
        world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid).LiquidCode is { } liquid && waters.Contains(liquid);

    public SimpleParticleProperties Motes()
    {
        // the renderer adds the evolved value on top of the colour, so it starts from half
        var c = Rgb(motes["color"], [255, 255, 255]);
        var fade = motes["fade"].AsArray<float>() is { Length: 3 } f ? f : [0, 0, 0];
        if (tint != null)
        {
            float share = fade.Sum() / c.Sum();
            c = Rgb(tint, Ember.Warm);
            // the game swaps red and blue here
            fade = [c[2] * share, c[1] * share, c[0] * share];
        }
        var size = motes["size"].AsArray<float>() is { Length: 2 } s ? s : [0.15f, 0.5f];
        return new(1, 2, ColorUtil.ToRgba(motes["opacity"].AsInt(255), c[0] / 2, c[1] / 2, c[2] / 2), new Vec3d(), new Vec3d(),
            Vec(motes["minVelocity"]), Vec(motes["maxVelocity"]), motes["life"].AsFloat(1), motes["gravity"].AsFloat(0), size[0], size[1])
        {
            VertexFlags = motes["glow"].AsInt(255),
            SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, motes["shrink"].AsFloat(0)),
            RedEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, fade[0]),
            GreenEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, fade[1]),
            BlueEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, fade[2]),
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -120f),
        };
    }

    static Vec3f Vec(JsonObject json) => json.AsArray<float>() is { Length: 3 } v ? new Vec3f(v[0], v[1], v[2]) : new Vec3f();

    static int[] Rgb(float[] tint, double age)
    {
        var (r, g, b) = Ember.Colour(tint, age);
        return [(int)(r * 255), (int)(g * 255), (int)(b * 255)];
    }

    static byte[] Tinted(byte[] light, float[]? tint)
    {
        if (tint == null) return light;
        var c = Rgb(tint, Ember.Warm);
        var hsv = ColorUtil.RgbToHsvInts(c[0], c[1], c[2]);
        return [(byte)(hsv[0] / ColorUtil.HueMul), (byte)Math.Min(hsv[1] / ColorUtil.SatMul, StrongestTint), light[2]];
    }

    static int[] Rgb(JsonObject json, int[] fallback) => json.AsArray<int>() is { Length: 3 } rgb ? rgb : fallback;

    static AssetLocation? Sound(JsonObject json, string code) => json["sounds"][code].AsString() is { } path ? new AssetLocation(path) : null;
}
