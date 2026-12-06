using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Flame
{
    public byte[]? Light { get; private init; }
    public byte[]? Embers => Light is { } l ? [l[0], l[1], (byte)(l[2] / 3)] : null;
    public int[] Color { get; private init; } = [255, 200, 40];
    public AssetLocation? Burn { get; private init; }
    public AssetLocation? Doused { get; private init; }
    public AssetLocation? Sizzle { get; private init; }
    public AssetLocation? Drip { get; private init; }
    HashSet<string> dousedBy = [];

    public static Flame From(JsonObject json) => new()
    {
        Light = json["lightHsv"].AsArray<byte>() is { Length: 3 } light ? light : null,
        Color = json["sparkColor"].AsArray<int>() is { Length: 3 } color ? color : [255, 200, 40],
        Burn = Sound(json, "burn"),
        Doused = Sound(json, "doused"),
        Sizzle = Sound(json, "sizzle"),
        Drip = Sound(json, "drip"),
        dousedBy = [.. (json["dousedBy"].AsArray<string>() ?? []).OfType<string>()],
    };

    public static Flame? Of(ICoreAPI api, string form) =>
        api.World.GetEntityType(new AssetLocation("sylvaren", "familiar-" + form))?.Client?.BehaviorsAsJsonObj
            ?.FirstOrDefault(b => b["code"].AsString() == "sylvaren.flame") is { } json ? From(json) : null;

    public bool Douses(IWorldAccessor world, BlockPos pos) =>
        world.BlockAccessor.GetBlock(pos, BlockLayersAccess.Fluid).LiquidCode is { } liquid && dousedBy.Contains(liquid);

    static AssetLocation? Sound(JsonObject json, string code) => json["sounds"][code].AsString() is { } path ? new AssetLocation(path) : null;
}
