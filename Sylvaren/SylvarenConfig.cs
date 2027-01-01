using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren;

public class SylvarenConfig
{
    const string File = "sylvaren.json";
    const string Calm = "sylvaren:calm", Breath = "sylvaren:breath", AuraRange = "sylvaren:aurarange", Reach = "sylvaren:perchreach";
    const string VisionRange = "sylvaren:visionrange", VisionPerRune = "sylvaren:visionperrune", VisionPoints = "sylvaren:visionpoints", Reveal = "sylvaren:revealseconds";
    const string Wither = "sylvaren:cuttingswither", Growth = "sylvaren:treegrowthspeed", Apart = "sylvaren:wildtreesapart";
    static readonly SylvarenConfig defaults = new();

    public double CalmShare { get; set; } = 0.5;
    public double BreathShare { get; set; } = 0.3;
    public double AuraRangeBlocks { get; set; } = 8;
    public double PerchReachBlocks { get; set; } = 3;
    public double VisionRangeBlocks { get; set; } = 16;
    public int VisionPointsPerRune { get; set; } = 2;
    public int VisionPointsInAll { get; set; } = 8;
    public double RevealSeconds { get; set; } = 3;
    public bool CuttingsWither { get; set; } = true;
    public double TreeGrowthSpeed { get; set; } = 1;
    public double BlocksBetweenWildTrees { get; set; } = 2500;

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
        world.SetDouble(Breath, GameMath.Clamp(config.BreathShare, 0, 1));
        world.SetDouble(AuraRange, GameMath.Clamp(config.AuraRangeBlocks, 0, 32));
        world.SetDouble(Reach, GameMath.Clamp(config.PerchReachBlocks, 0, 16));
        world.SetDouble(VisionRange, GameMath.Clamp(config.VisionRangeBlocks, 1, 32));
        world.SetInt(VisionPerRune, GameMath.Clamp(config.VisionPointsPerRune, 1, 8));
        world.SetInt(VisionPoints, GameMath.Clamp(config.VisionPointsInAll, 1, 32));
        world.SetDouble(Reveal, GameMath.Clamp(config.RevealSeconds, 0.5, 30));
        world.SetBool(Wither, config.CuttingsWither);
        world.SetDouble(Growth, GameMath.Clamp(config.TreeGrowthSpeed, 0, 100));
        world.SetDouble(Apart, GameMath.Clamp(config.BlocksBetweenWildTrees, 500, 10000));
    }

    public static double CalmOf(IWorldAccessor world) => world.Config.GetDouble(Calm, defaults.CalmShare);

    public static double BreathOf(IWorldAccessor world) => world.Config.GetDouble(Breath, defaults.BreathShare);

    public static double AuraRangeOf(IWorldAccessor world) => world.Config.GetDouble(AuraRange, defaults.AuraRangeBlocks);

    public static double ReachOf(IWorldAccessor world) => world.Config.GetDouble(Reach, defaults.PerchReachBlocks);

    public static double VisionRangeOf(IWorldAccessor world) => world.Config.GetDouble(VisionRange, defaults.VisionRangeBlocks);

    public static int VisionPerRuneOf(IWorldAccessor world) => world.Config.GetInt(VisionPerRune, defaults.VisionPointsPerRune);

    public static int VisionPointsOf(IWorldAccessor world) => world.Config.GetInt(VisionPoints, defaults.VisionPointsInAll);

    public static double RevealSecondsOf(IWorldAccessor world) => world.Config.GetDouble(Reveal, defaults.RevealSeconds);

    public static bool CuttingsWitherIn(IWorldAccessor world) => world.Config.GetBool(Wither, defaults.CuttingsWither);

    public static double TreeGrowthSpeedIn(IWorldAccessor world) => world.Config.GetDouble(Growth, defaults.TreeGrowthSpeed);

    public static double BlocksBetweenWildTreesIn(IWorldAccessor world) => world.Config.GetDouble(Apart, defaults.BlocksBetweenWildTrees);
}
