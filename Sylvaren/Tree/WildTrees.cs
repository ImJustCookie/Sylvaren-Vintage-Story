using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// the rare aethorns that come with the land, already grown
public class WildTrees : ModSystem
{
    const string SaveKey = "sylvaren:wild";
    const int Size = GlobalConstants.ChunkSize, Middle = Size / 2;
    const int Salt = 0x5D1A;

    // in chunks
    const int Furthest = 200;

    // written by the thread that makes the land
    readonly List<(int X, int Z)> known = [];
    ICoreServerAPI api = null!;
    IWorldGenBlockAccessor land = null!;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Server;

    // after the game's own trees and flowers
    public override double ExecuteOrder() => 0.6;

    public override void StartServerSide(ICoreServerAPI api)
    {
        this.api = api;
        api.Event.SaveGameLoaded += () =>
        {
            foreach (var at in (api.WorldManager.SaveGame.GetData<int[]>(SaveKey) ?? []).Chunk(2)) known.Add((at[0], at[1]));
        };
        api.Event.GameWorldSave += () => api.WorldManager.SaveGame.StoreData(SaveKey, Known.SelectMany(at => new[] { at.X, at.Z }).ToArray());
        api.Event.GetWorldgenBlockAccessor(chunks => land = chunks.GetBlockAccessor(true));
        api.Event.ChunkColumnGeneration(OnColumn, EnumWorldGenPass.Vegetation, "standard");
    }

    // looks at the land without keeping it, further and further away; null when there is none that far
    public void FindNearest(BlockPos to, Action<(int X, int Z)?> then)
    {
        var from = (to.X, to.Z);
        var known = Known;
        var nearest = known.OrderBy(at => Wilderness.Distance(at, from)).Select(at => ((int X, int Z)?)at).FirstOrDefault();
        double within = nearest is { } near ? Wilderness.Distance(near, from) : double.MaxValue;
        var drawn = new Queue<(int X, int Z)>(
            (from x in Enumerable.Range(to.X / Size - Furthest, 2 * Furthest) from z in Enumerable.Range(to.Z / Size - Furthest, 2 * Furthest) where Draw(x, z) != null select MiddleOf(x, z))
            .Where(at => Wilderness.Distance(at, from) < within && Wilderness.IsFarEnough(at, Spawn, known))
            .OrderBy(at => Wilderness.Distance(at, from)));
        Next();

        void Next()
        {
            if (!drawn.TryDequeue(out var at))
            {
                then(nearest);
                return;
            }
            var column = new Vec2i(at.X / Size, at.Z / Size);
            api.WorldManager.PeekChunkColumn(column.X, column.Y, new ChunkPeekOptions
            {
                // the soil comes after the rock
                UntilPass = EnumWorldGenPass.TerrainFeatures,
                OnGenerated = seen => api.Event.EnqueueMainThreadTask(() =>
                {
                    if (FootIn(seen[column], column.X, column.Y) == null) Next();
                    else MakeSure(at);
                }, "sylvaren-wild"),
            });
        }

        // there may be no room for it, only that column is made to know
        void MakeSure((int X, int Z) at) => api.WorldManager.LoadChunkColumnPriority(at.X / Size, at.Z / Size, new ChunkLoadOptions
        {
            OnLoaded = () =>
            {
                if (Known.Contains(at)) then(at);
                else Next();
            },
        });
    }

    (int X, int Z) Spawn => (api.WorldManager.MapSizeX / 2, api.WorldManager.MapSizeZ / 2);

    static (int X, int Z) MiddleOf(int chunkX, int chunkZ) => (chunkX * Size + Middle, chunkZ * Size + Middle);

    // the few columns that may have one, always the same in a world, with their luck
    LCGRandom? Draw(int chunkX, int chunkZ)
    {
        var random = new LCGRandom(api.WorldManager.Seed ^ Salt);
        random.InitPositionSeed(chunkX, chunkZ);
        return random.NextInt(Wilderness.OneIn) == 0 ? random : null;
    }

    List<(int X, int Z)> Known
    {
        get
        {
            lock (known) return [.. known];
        }
    }

    void OnColumn(IChunkColumnGenerateRequest request)
    {
        Plant(request);
        // the game has just put its own trees and flowers in this column
        foreach (var (x, z) in Known)
            if (Math.Abs(x / Size - request.ChunkX) <= 1 && Math.Abs(z / Size - request.ChunkZ) <= 1) Clear(x / Size, z / Size);
    }

    void Clear(int chunkX, int chunkZ)
    {
        if (Draw(chunkX, chunkZ) is not { } random || ColumnAt(chunkX, chunkZ) is not { } chunks || FootIn(chunks, chunkX, chunkZ) is not ({ } foot, { } color)) return;
        var (height, seed) = TreeOf(random);
        WildClearing.Cut(land, foot, height);
        new WildGrove(api.World, land, foot, height).Sow(color, seed);
    }

    static (int Height, int Seed) TreeOf(LCGRandom random) => (Wilderness.HeightOf(random.NextDouble()), random.NextInt(int.MaxValue));

    void Plant(IChunkColumnGenerateRequest request)
    {
        if (Draw(request.ChunkX, request.ChunkZ) is not { } random) return;

        if (FootIn(request.Chunks, request.ChunkX, request.ChunkZ) is not ({ } foot, { } color)) return;
        var (height, seed) = TreeOf(random);
        if (!Wilderness.IsFarEnough((foot.X, foot.Z), Spawn, Known) || foot.Y + height + 4 >= api.WorldManager.MapSizeY) return;

        var shape = Shape.InTheWild(new AethornBlocks(api.World, color), land, foot, seed, height);
        if (shape.IsTight) return;
        WildClearing.Cut(land, foot, height);
        foreach (var step in shape.Trunk.Concat(shape.Rest).Concat(shape.Heart)) Set(foot.AddCopy(step.At.X, step.At.Y, step.At.Z), step.Block);
        Light(request.ChunkX, request.ChunkZ, foot.Y + height);
        var (at, _, heart) = shape.Heart[^1];
        var place = foot.AddCopy(at.X, at.Y, at.Z);
        land.SpawnBlockEntity(api.World.GetBlock(heart).EntityClass, place);
        (land.GetBlockEntity(place) as BlockEntityHeart)?.BeWild(seed, height, foot, shape, api.World.Calendar?.TotalDays ?? 0);
        lock (known) known.Add((foot.X, foot.Z));
        api.Logger.Notification("Sylvaren: a wild aethorn, {0}, {1} blocks high, at {2}", color, height, foot);
    }

    // some of the land around has had its light already
    void Light(int chunkX, int chunkZ, int top)
    {
        for (int x = chunkX - 1; x <= chunkX + 1; x++)
            for (int z = chunkZ - 1; z <= chunkZ + 1; z++)
            {
                if (ColumnAt(x, z) is not { } chunks) continue;
                var map = chunks[0].MapChunk;
                map.YMax = (ushort)Math.Max(map.YMax, top);
                api.WorldManager.SunFloodChunkColumnForWorldGen(chunks, x, z);
                land.RunScheduledBlockLightUpdates(x, z);
            }
    }

    IServerChunk[]? ColumnAt(int chunkX, int chunkZ)
    {
        var chunks = Enumerable.Range(0, api.WorldManager.MapSizeY / Size).Select(y => land.GetChunk(chunkX, y, chunkZ)).OfType<IServerChunk>().ToArray();
        return chunks.Length == api.WorldManager.MapSizeY / Size ? chunks : null;
    }

    // where something grows, bare rock and gravel would leave it alone
    static bool IsGround(Block block) => Land.IsDeepSnow(block) || Land.SiteOf(block) == Site.Natural && block.BlockMaterial is EnumBlockMaterial.Soil or EnumBlockMaterial.Sand;

    void Set(BlockPos at, int block)
    {
        land.SetBlock(block, at);
        if (api.World.GetBlock(block).LightHsv[2] > 0) land.ScheduleBlockLightUpdate(at, 0, block);
    }

    // in the middle of the column, a giant just fits in those around; null where the land does not suit it
    (BlockPos Foot, string Color)? FootIn(IServerChunk[] chunks, int chunkX, int chunkZ)
    {
        var map = chunks[0].MapChunk;
        var heights = map.WorldGenTerrainHeightMap;
        int ground = heights[Middle * Size + Middle], region = api.WorldManager.RegionSize;
        var (x, z) = MiddleOf(chunkX, chunkZ);
        int climate = map.MapRegion.ClimateMap.GetUnpaddedColorLerpedForNormalizedPos((float)(x % region) / region, (float)(z % region) / region);
        float temperature = Climate.GetScaledAdjustedTemperatureFloat(climate >> 16 & 0xFF, ground + 1 - api.World.SeaLevel), rain = Climate.GetRainFall(climate >> 8 & 0xFF, ground + 1) / 255f;
        var around = (from dx in (int[])[8, 16, 24] from dz in (int[])[8, 16, 24] select (int)heights[dz * Size + dx]).ToList();
        if (!Wilderness.Suits(temperature, rain, around.Max() - around.Min(), IsGround(BlockAt(chunks, ground)) && !IsUnderWater(chunks, ground + 1))) return null;
        return (new BlockPos(x, ground + 1, z, 0), Wilderness.ColorOf(temperature, rain)!);
    }

    Block BlockAt(IServerChunk[] chunks, int y) => api.World.GetBlock(DataAt(chunks, y).GetBlockId(IndexOf(y), BlockLayersAccess.Solid));

    static bool IsUnderWater(IServerChunk[] chunks, int y) => DataAt(chunks, y).GetFluid(IndexOf(y)) != 0;

    static IChunkBlocks DataAt(IServerChunk[] chunks, int y)
    {
        chunks[y / Size].Unpack();
        return chunks[y / Size].Data;
    }

    static int IndexOf(int y) => (y % Size * Size + Middle) * Size + Middle;
}
