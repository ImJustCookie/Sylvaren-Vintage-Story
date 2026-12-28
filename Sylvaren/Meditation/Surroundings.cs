using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Meditation;
using Sylvaren.Tree;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace Sylvaren.Meditation;

public static class Surroundings
{
    const double Above = 1.5;

    static readonly string[] remains = ["carcass-", "drycarcass-", "bonyremains-"];
    const int Sparse = 2, Meadow = 2;

    static readonly string[] flames = ["lantern", "candle", "bunchocandles"];

    // blocks change rarely, so the caller keeps this and walks them again only now and then
    public static List<(Trace Trace, (double, double, double) At, BlockPos From)> Blocks(IWorldAccessor world, Vec3d centre)
    {
        int range = (int)SylvarenConfig.VisionRangeOf(world);
        var traces = new List<(Trace, (double, double, double), BlockPos)>();
        var middle = centre.AsBlockPos;
        world.BlockAccessor.WalkBlocks(middle.AddCopy(-range), middle.AddCopy(range), (block, x, y, z) =>
        {
            if (block.Id == 0) return;
            if (TraceOf(world, block, x, y, z) is { } trace) traces.Add((trace, (x + 0.5, y + Above, z + 0.5), new(x, y, z, middle.dimension)));
            else if (y == middle.Y + 1 && IsTrunk(world, block, x, y, z))
            {
                var (dx, dz) = Vision.Towards(middle.X - x, middle.Z - z);
                if (world.BlockAccessor.GetBlock(new BlockPos(x + dx, y, z + dz, middle.dimension)).Id == 0)
                    traces.Add((Trace.Trunk, (x + dx + 0.5, y + 0.5, z + dz + 0.5), new(x, y, z, middle.dimension)));
            }
        });
        return traces;
    }

    public static List<Point> Of(ICoreServerAPI api, IServerPlayer player, Vec3d centre, List<(Trace Trace, (double, double, double) At, BlockPos From)> blocks)
    {
        var world = api.World;
        int range = (int)SylvarenConfig.VisionRangeOf(world);
        var traces = blocks.Select(seen => (seen.Trace, seen.At)).ToList();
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

    public static bool Holds(IWorldAccessor world, (Trace Trace, (double, double, double) At, BlockPos From) seen)
    {
        var at = seen.From;
        var block = world.BlockAccessor.GetBlock(at);
        if (block.Id == 0) return false;
        return seen.Trace == Trace.Trunk ? IsTrunk(world, block, at.X, at.Y, at.Z) : TraceOf(world, block, at.X, at.Y, at.Z) == seen.Trace;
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
        if (path.StartsWith("flower-", StringComparison.Ordinal)) return Vision.IsAmongFlowers(FlowersAround(world, x, y, z)) ? Trace.Flowers : null;
        if (block.LiquidCode == "water") return x % Sparse == 0 && z % Sparse == 0 && IsOpenWater(world, x, y, z) ? Trace.Water : null;
        if (block.LightHsv[2] == 0) return null;
        if (path.StartsWith("torch-", StringComparison.Ordinal)) return block.Variant["state"] == "lit" ? Trace.Fire : null;
        if (Starts(path, flames)) return Trace.Fire;
        var pos = new BlockPos(x, y, z);
        return block.GetInterface<IHeatSource>(world, pos)?.GetHeatStrength(world, pos, pos) > 0 ? Trace.Fire : null;
    }

    static int FlowersAround(IWorldAccessor world, int x, int y, int z)
    {
        int flowers = -1;
        world.BlockAccessor.WalkBlocks(new BlockPos(x - Meadow, y - 1, z - Meadow), new BlockPos(x + Meadow, y + 1, z + Meadow), (block, _, _, _) =>
        {
            if (block.Code?.Path.StartsWith("flower-", StringComparison.Ordinal) == true) flowers++;
        });
        return flowers;
    }

    // not a bucket spilled on the floor
    static bool IsOpenWater(IWorldAccessor world, int x, int y, int z)
    {
        var blocks = world.BlockAccessor;
        return blocks.GetBlock(new BlockPos(x, y + 1, z)).Id == 0
            && blocks.GetBlock(new BlockPos(x + 1, y, z)).LiquidCode == "water" && blocks.GetBlock(new BlockPos(x, y, z + 1)).LiquidCode == "water";
    }

    // an aethorn, or a tree at least two logs wide both ways
    static bool IsTrunk(IWorldAccessor world, Block block, int x, int y, int z)
    {
        if (block is BlockAethornWood) return true;
        if (!IsLog(block)) return false;
        for (int dx = -1; dx <= 1; dx += 2)
            for (int dz = -1; dz <= 1; dz += 2)
                if (Log(x + dx, z) && Log(x, z + dz) && Log(x + dx, z + dz)) return true;
        return false;

        bool Log(int atX, int atZ) => IsLog(world.BlockAccessor.GetBlock(new BlockPos(atX, y, atZ)));
    }

    // grown, not a wall of logs
    static bool IsLog(Block block) => block.Code?.Path.StartsWith("log-grown-", StringComparison.Ordinal) == true;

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
