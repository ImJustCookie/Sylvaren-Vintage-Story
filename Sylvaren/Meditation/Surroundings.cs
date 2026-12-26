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

    public static List<Point> Of(ICoreServerAPI api, IServerPlayer player, Vec3d centre, List<(Trace, (double, double, double))> blocks)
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
        if (Dark(world, player, centre) is { } dark) traces.Add((Trace.Dark, dark));
        return Vision.Points((centre.X, centre.Y, centre.Z), range, SylvarenConfig.VisionPerRuneOf(world), SylvarenConfig.VisionPointsOf(world),
            traces, creatures, Moon(api, centre));
    }

    public static bool Holds(IWorldAccessor world, (Trace Trace, (double X, double Y, double Z) At) trace)
    {
        int x = (int)Math.Floor(trace.At.X), y = (int)Math.Floor(trace.At.Y - Above), z = (int)Math.Floor(trace.At.Z);
        var block = world.BlockAccessor.GetBlock(new BlockPos(x, y, z));
        return block.Id != 0 && TraceOf(world, block, x, y, z) == trace.Trace;
    }

    static (double, double, double)? Dark(IWorldAccessor world, IServerPlayer player, Vec3d centre)
    {
        var room = world.Api.ModLoader.GetModSystem<RoomRegistry>().GetRoomForPosition(centre.AsBlockPos);
        if (!Vision.IsDark(room.ExitCount, room.SkylightCount, room.NonSkylightCount, Shines(player.Entity.LeftHandItemSlot) || Shines(player.Entity.RightHandItemSlot))) return null;
        var blocks = world.BlockAccessor;
        var free = new List<(double, double, double)>();
        var at = new BlockPos(centre.AsBlockPos.dimension);
        for (at.X = room.Location.X1; at.X <= room.Location.X2; at.X++)
            for (at.Y = room.Location.Y1; at.Y <= room.Location.Y2; at.Y++)
                for (at.Z = room.Location.Z1; at.Z <= room.Location.Z2; at.Z++)
                {
                    if (!room.Contains(at)) continue;
                    var block = blocks.GetBlock(at);
                    // our chalk glows, it would light every room it is drawn in
                    if (block.Code?.Domain != "sylvaren" && block.GetLightHsv(blocks, at)[2] > 0) return null;
                    if (block.Id == 0) free.Add((at.X + 0.5, at.Y + 0.5, at.Z + 0.5));
                }
        if (free.Count == 0) return null;
        var (from, to) = (room.Location.Start, room.Location.End);
        return Vision.DarkSpot(free, ((from.X + to.X + 1) / 2.0, (from.Y + to.Y + 1) / 2.0, (from.Z + to.Z + 1) / 2.0), (centre.X, centre.Y + Above, centre.Z));
    }

    static bool Shines(ItemSlot? hand) =>
        hand?.Itemstack is { } held && held.Collectible.Code.Domain != "sylvaren" && held.Collectible.GetLightHsv(null, null, held) is { } light && light[2] > 0;

    static Trace? TraceOf(IWorldAccessor world, Block block, int x, int y, int z)
    {
        string path = block.Code?.Path ?? "";
        if (Starts(path, remains)) return Trace.Remains;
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
        int region = api.World.BlockAccessor.RegionSize;
        // overcast and haze skies are thick, clear ones thin; opaqueness alone misses them
        var sim = weather.getOrCreateWeatherSimForRegion((int)centre.X / region, (int)centre.Z / region);
        double clouds = sim is { NewWePattern: { } next, OldWePattern: { } last }
            ? next.State.nowbaseThickness * sim.Weight + last.State.nowbaseThickness * (1 - sim.Weight) : 1;
        return Vision.MoonVisible(sun.Y, moon.Y, open, weather.GetPrecipitation(centre), clouds) ? (moon.X, moon.Y, moon.Z) : null;
    }
}
