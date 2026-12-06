using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren;

public class SylvarenConfig
{
    const string File = "sylvaren.json";
    const string Calm = "sylvaren:calm", CalmRange = "sylvaren:calmrange", Reach = "sylvaren:perchreach";
    static readonly SylvarenConfig defaults = new();

    public double CalmShare { get; set; } = 0.5;
    public double CalmRangeBlocks { get; set; } = 8;
    public double PerchReachBlocks { get; set; } = 3;

    // world config goes to clients on join
    public static void Load(ICoreServerAPI api)
    {
        SylvarenConfig config;
        try
        {
            config = api.LoadModConfig<SylvarenConfig>(File) ?? new();
            api.StoreModConfig(config, File);
        }
        catch (Exception e)
        {
            api.Logger.Error("Sylvaren: could not read ModConfig/{0}, keeping the file and using defaults: {1}", File, e.Message);
            config = new();
        }
        var world = api.World.Config;
        world.SetDouble(Calm, GameMath.Clamp(config.CalmShare, 0, 1));
        world.SetDouble(CalmRange, GameMath.Clamp(config.CalmRangeBlocks, 0, 32));
        world.SetDouble(Reach, GameMath.Clamp(config.PerchReachBlocks, 0, 16));
    }

    public static double CalmOf(IWorldAccessor world) => world.Config.GetDouble(Calm, defaults.CalmShare);

    public static double CalmRangeOf(IWorldAccessor world) => world.Config.GetDouble(CalmRange, defaults.CalmRangeBlocks);

    public static double ReachOf(IWorldAccessor world) => world.Config.GetDouble(Reach, defaults.PerchReachBlocks);
}
