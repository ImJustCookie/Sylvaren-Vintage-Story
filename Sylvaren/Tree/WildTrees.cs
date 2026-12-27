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

    static readonly string[] colors = ["blood", "bone", "night", "bramble", "yew", "cherry"];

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

    public (int X, int Z)? Nearest(BlockPos to) =>
        Known.OrderBy(at => Wilderness.Distance(at, (to.X, to.Z))).Select(at => ((int X, int Z)?)at).FirstOrDefault();

    List<(int X, int Z)> Known
    {
        get
        {
            lock (known) return [.. known];
        }
    }

    void OnColumn(IChunkColumnGenerateRequest request)
    {
        var random = new LCGRandom(api.WorldManager.Seed ^ Salt);
        random.InitPositionSeed(request.ChunkX, request.ChunkZ);
        if (random.NextInt(Wilderness.OneIn) != 0) return;

        // in the middle of its column: a giant just fits in the columns around
        var heights = request.Chunks[0].MapChunk.WorldGenTerrainHeightMap;
        var foot = new BlockPos(request.ChunkX * Size + Middle, heights[Middle * Size + Middle] + 1, request.ChunkZ * Size + Middle, 0);
        var spawn = (api.WorldManager.MapSizeX / 2, api.WorldManager.MapSizeZ / 2);
        int height = Wilderness.HeightOf(random.NextDouble()), seed = random.NextInt(int.MaxValue);
        string color = colors[random.NextInt(colors.Length)];
        if (!Wilderness.IsFarEnough((foot.X, foot.Z), spawn, Known) || foot.Y + height + 4 >= api.WorldManager.MapSizeY || !Suits(foot, heights)) return;

        var shape = Shape.InTheWild(new AethornBlocks(api.World, color), land, foot, seed, height);
        if (shape.IsTight) return;
        foreach (var step in shape.Trunk.Concat(shape.Rest).Concat(shape.Heart)) Set(foot.AddCopy(step.At.X, step.At.Y, step.At.Z), step.Block);
        var (at, _, heart) = shape.Heart[^1];
        var place = foot.AddCopy(at.X, at.Y, at.Z);
        land.SpawnBlockEntity(api.World.GetBlock(heart).EntityClass, place);
        (land.GetBlockEntity(place) as BlockEntityHeart)?.BeWild(seed, height, foot, api.World.Calendar?.TotalDays ?? 0);
        lock (known) known.Add((foot.X, foot.Z));
        api.Logger.Notification("Sylvaren: a wild aethorn, {0}, {1} blocks high, at {2}", color, height, foot);
    }

    void Set(BlockPos at, int block)
    {
        land.SetBlock(block, at);
        if (api.World.GetBlock(block).LightHsv[2] > 0) land.ScheduleBlockLightUpdate(at, 0, block);
    }

    bool Suits(BlockPos foot, ushort[] heights)
    {
        if (land.GetBlock(foot, BlockLayersAccess.Fluid).Id != 0 || land.GetClimateAt(foot, EnumGetClimateMode.WorldGenValues) is not { } climate) return false;
        var around = (from x in (int[])[8, 16, 24] from z in (int[])[8, 16, 24] select (int)heights[z * Size + x]).ToList();
        return Wilderness.Suits(climate.Temperature, climate.Rainfall, around.Max() - around.Min(), land.GetBlock(foot.DownCopy()).Fertility > 0);
    }
}
