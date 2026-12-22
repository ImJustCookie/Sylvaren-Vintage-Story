using System;
using System.Collections.Generic;
using Sylvaren.Core.Meditation;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace Sylvaren.Meditation;

public static class Surroundings
{
    const double Above = 1.5;

    static readonly string[] remains = ["carcass-", "drycarcass-", "bonyremains-"];
    static readonly string[] paths = ["stonepath", "woodenpath", "packeddirt"];
    static readonly string[] flames = ["lantern", "candle", "bunchocandles"];

    // blocks change rarely, so the caller keeps this and walks them again only now and then
    public static List<(Trace, (double, double, double))> Blocks(IWorldAccessor world, Vec3d centre)
    {
        int range = (int)SylvarenConfig.VisionRangeOf(world);
        var traces = new List<(Trace, (double, double, double))>();
        var middle = centre.AsBlockPos;
        world.BlockAccessor.WalkBlocks(middle.AddCopy(-range), middle.AddCopy(range), (block, x, y, z) =>
        {
            if (block.Id != 0 && TraceOf(world, block, x, y, z) is { } trace) traces.Add((trace, (x + 0.5, y + Above, z + 0.5)));
        });
        return traces;
    }

    public static List<Point> Of(ICoreServerAPI api, Vec3d centre, List<(Trace, (double, double, double))> blocks)
    {
        var world = api.World;
        int range = (int)SylvarenConfig.VisionRangeOf(world);
        var traces = new List<(Trace, (double, double, double))>(blocks);
        var creatures = new List<(string, (double, double, double))>();
        foreach (var entity in world.GetEntitiesAround(centre, range, range, e => e.IsCreature && e is not EntityPlayer))
        {
            // rounded, or a grazing beast would resend the vision every time
            var top = (Snap(entity.Pos.X), Snap(entity.Pos.Y + entity.SelectionBox.Y2 + 0.5), Snap(entity.Pos.Z));
            if (entity.Alive) creatures.Add((entity.Code.FirstCodePart(), top));
            else if (entity.GetBehavior<EntityBehaviorHarvestable>() is { IsHarvested: false }) traces.Add((Trace.Remains, top));
        }
        return Vision.Points((centre.X, centre.Y, centre.Z), range, SylvarenConfig.VisionPerRuneOf(world), SylvarenConfig.VisionPointsOf(world),
            traces, creatures, Moon(api, centre));
    }

    static Trace? TraceOf(IWorldAccessor world, Block block, int x, int y, int z)
    {
        string path = block.Code?.Path ?? "";
        if (Starts(path, remains)) return Trace.Remains;
        if (Starts(path, paths)) return Trace.Path;
        if (block.LightHsv[2] == 0) return null;
        if (path.StartsWith("torch-", StringComparison.Ordinal)) return block.Variant["state"] == "lit" ? Trace.Fire : null;
        if (Starts(path, flames)) return Trace.Fire;
        var pos = new BlockPos(x, y, z);
        return block.GetInterface<IHeatSource>(world, pos)?.GetHeatStrength(world, pos, pos) > 0 ? Trace.Fire : null;
    }

    static bool Starts(string path, string[] prefixes)
    {
        foreach (var prefix in prefixes)
            if (path.StartsWith(prefix, StringComparison.Ordinal)) return true;
        return false;
    }

    static double Snap(double value) => Math.Round(value * 2) / 2;

    static (double, double, double)? Moon(ICoreServerAPI api, Vec3d centre)
    {
        var calendar = api.World.Calendar;
        var sun = calendar.GetSunPosition(centre, calendar.TotalDays);
        var moon = calendar.GetMoonPosition(centre, calendar.TotalDays).Normalize();
        var weather = api.ModLoader.GetModSystem<WeatherSystemServer>();
        bool open = centre.Y >= api.World.BlockAccessor.GetRainMapHeightAt(centre.AsBlockPos);
        return Vision.MoonVisible(sun.Y, moon.Y, open, weather.GetPrecipitation(centre), weather.WeatherDataSlowAccess.GetBlendedCloudOpaqueness(centre))
            ? (moon.X, moon.Y, moon.Z) : null;
    }
}
