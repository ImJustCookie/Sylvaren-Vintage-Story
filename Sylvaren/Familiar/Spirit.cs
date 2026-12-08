using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Spirit
{
    public byte[]? Light { get; private init; }
    // put out by water: steam, embers, no motes
    public bool Doused { get; private init; }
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
    JsonObject motes = null!;
    HashSet<string> waters = [];

    public static Spirit From(JsonObject json) => new()
    {
        Light = json["lightHsv"].AsArray<byte>() is { Length: 3 } light ? light : null,
        Doused = json["doused"].AsBool(),
        OnLand = json["motes"]["onLand"].AsFloat(1),
        InRain = json["motes"]["inRain"].AsFloat(1),
        InWater = json["motes"]["inWater"].AsFloat(1),
        Spread = json["motes"]["spread"].AsFloat(1),
        PrintHot = Rgb(json["prints"]["hot"], [255, 255, 255]),
        PrintCold = Rgb(json["prints"]["cold"], [0, 0, 0]),
        PrintOpacity = json["prints"]["opacity"].AsFloat(0.6f),
        Idle = Sound(json, "idle"),
        Enter = Sound(json, "enter"),
        Wet = Sound(json, "wet"),
        Rain = Sound(json, "rain"),
        Die = Sound(json, "die"),
        motes = json["motes"],
        waters = [.. (json["waters"].AsArray<string>() ?? []).OfType<string>()],
    };

    public static Spirit? Of(ICoreAPI api, string form) =>
        Summon.TypeOf(api.World, form)?.Client?.BehaviorsAsJsonObj
            ?.FirstOrDefault(b => b["code"].AsString() == "sylvaren.spirit") is { } json ? From(json) : null;

    public bool InWaterAt(IWorldAccessor world, BlockPos pos) =>
        world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid).LiquidCode is { } liquid && waters.Contains(liquid);

    public SimpleParticleProperties Motes()
    {
        // the renderer adds the evolved value on top of the colour, so it starts from half
        var c = Rgb(motes["color"], [255, 255, 255]);
        var fade = motes["fade"].AsArray<float>() is { Length: 3 } f ? f : [0, 0, 0];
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

    static int[] Rgb(JsonObject json, int[] fallback) => json.AsArray<int>() is { Length: 3 } rgb ? rgb : fallback;

    static AssetLocation? Sound(JsonObject json, string code) => json["sounds"][code].AsString() is { } path ? new AssetLocation(path) : null;
}
