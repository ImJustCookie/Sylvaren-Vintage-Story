using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

// knows the tree it lives in
public class BlockEntityHeart : BlockEntity
{
    const int WatchEvery = 30000, WorkEvery = 50, PerWork = 100, WaitForSomeone = 2000;

    // a wounded tree gets back a fiftieth of itself a day
    const int HealShare = 50, LeastHealed = 40;

    // the size it is growing from, itself when it is being planted, 0 once whole
    int from;
    double counted;
    bool isShaping, isMoving;
    Queue<Step>? work;
    long working;

    public int Seed { get; private set; }

    public int Height { get; private set; }

    // in months of a fine garden
    public double Age { get; private set; }

    // no room for its next size when it last tried
    public bool IsTight { get; private set; }

    public bool IsWhole => from == 0;

    public BlockPos? Foot { get; private set; }

    public BlockFacing Side { get; private set; } = BlockFacing.NORTH;

    public int Width { get; private set; } = 1;

    public float[] Tint { get; private set; } = [1, 1, 1];

    public IEnumerable<BlockPos> Blocks => ((BlockHeart)Block).PlaceAt((0, 0, 0)).Blocks.Select(part => Pos.AddCopy(part.X, part.Y, part.Z));

    // the heart any of its blocks belongs to
    public static BlockEntityHeart? At(IWorldAccessor world, BlockPos pos)
    {
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
                for (int z = -2; z <= 2; z++)
                    if (world.BlockAccessor.GetBlockEntity(pos.AddCopy(x, y, z)) is BlockEntityHeart heart && heart.Blocks.Contains(pos)) return heart;
        return null;
    }

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api.Side == EnumAppSide.Server)
        {
            RegisterGameTickListener(_ => Tend(), WatchEvery);
            Felling?.Add(this);
            return;
        }
        Side = BlockFacing.FromCode(Block.Variant["side"]);
        Width = ((BlockHeart)Block).PlaceAt((0, 0, 0)).Width;
        Tint = Block.Attributes["tints"][Block.Variant["color"]].AsArray<float>(Tint);
        Renderer?.Add(this);
        Leaves?.Follow(this);
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        Felling?.Remove(this);
        Renderer?.Remove(this);
        Leaves?.Leave(this);
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        Felling?.Remove(this);
        Renderer?.Remove(this);
        // once its leaves are gone
        if (Leaves is { } leaves) Api.Event.RegisterCallback(_ => leaves.Leave(this), 15000);
        if (isMoving || Api is not ICoreServerAPI || Foot is not { } foot) return;
        foreach (int height in (int[])[Height, from])
            if (height > 0) Api.ModLoader.GetModSystem<DyingTrees>().Add(Seed, height, Block.Variant["color"], foot);
    }

    Felling? Felling => Api?.Side == EnumAppSide.Server ? Api.ModLoader.GetModSystem<Felling>() : null;

    HeartRenderer? Renderer => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<HeartRenderer>() : null;

    LeafTint? Leaves => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<LeafTint>() : null;

    internal void Begin(int seed, int height, BlockPos foot, IEnumerable<Step> rest)
    {
        (Seed, Height, Foot, from) = (seed, height, foot.Copy(), height);
        (Age, counted) = (Growth.AgeOf(height), Api.World.Calendar.TotalDays);
        MarkDirty();
        Work(rest);
    }

    // made with the land, before there is a world around it
    internal void BeWild(int seed, int height, BlockPos foot, double today) =>
        (Seed, Height, Foot, Age, counted) = (seed, height, foot.Copy(), Growth.AgeOf(height), today);

    void GoOnFrom(BlockEntityHeart before, int height, IEnumerable<Step> rest)
    {
        (Seed, Height, Foot, from) = (before.Seed, height, before.Foot, before.Height);
        (Age, counted) = (before.Age, before.counted);
        MarkDirty();
        Work(rest);
    }

    // its garden is counted once a day, its animals are watched in between
    void Tend()
    {
        if (Foot is not { } foot || !Land.IsLoaded(Api.World.BlockAccessor, foot, Grove.Reach(Height))) return;
        Garden.Watch(Api.World, foot, Height);
        if (isShaping || work != null) return;
        // stopped before it was whole
        if (from > 0)
        {
            Find(Height, from == Height ? 0 : from, Place(foot), shape => Work(shape.Rest));
            return;
        }
        double days = Api.World.Calendar.TotalDays - counted;
        if (days is >= 0 and < 1) return;
        counted += days;
        Save();
        Find(Height, 0, Place(foot), shape =>
        {
            int healed = Math.Max(LeastHealed, shape.Size / HealShare) * (int)Math.Clamp(days, 1, HealShare);
            // a wounded tree does not get older
            if (shape.Rest.Count <= healed) GetOlder(Math.Max(0, days) / Api.World.Calendar.DaysPerMonth, Garden.Around(Api.World, foot, Height));
            if (!isShaping) Work(shape.Rest.Take(healed));
        });
    }

    public void GetOlder(double months, Grove garden)
    {
        Age = Growth.Older(Age, months, garden.Pace, Height);
        Save();
        if (Growth.HeightAt(Age, garden.Richness, Height) > Height && Growth.After(Height) is { } next && from == 0 && !isShaping && work == null) Find(next.Height, Height, null, shape => Grow(next.Height, shape));
    }

    void Grow(int height, Shape shape)
    {
        IsTight = shape.IsTight || !Planting.IsStillFree(Api.World, Foot!, shape);
        if (IsTight) return;
        if (Planting.IsSomeoneIn(Api.World, Foot!, shape))
        {
            isShaping = true;
            RegisterDelayedCallback(_ =>
            {
                isShaping = false;
                Grow(height, shape);
            }, WaitForSomeone);
            return;
        }
        isMoving = true;
        Api.World.BlockAccessor.SetBlock(0, Pos);
        Planting.SetTrunk(Api.World, Foot!, shape).GoOnFrom(this, height, shape.Rest);
    }

    void Find(int height, int before, HeartPlace? heart, System.Action<Shape> then)
    {
        isShaping = true;
        Shape.Find(Api, new AethornBlocks(Api.World, Block.Variant["color"]), Foot!, Seed, height, before, heart, shape =>
        {
            isShaping = false;
            // killed or unloaded meanwhile
            if (Api.World.BlockAccessor.GetBlockEntity(Pos) == this) then(shape);
        });
    }

    void Work(IEnumerable<Step> steps)
    {
        work = new(steps);
        working = RegisterGameTickListener(_ =>
        {
            for (int n = 0; n < PerWork && work.TryDequeue(out var step); n++) Planting.Take(Api.World, Foot!, step);
            Api.World.BulkBlockAccessor.Commit();
            if (work.Count > 0) return;
            UnregisterGameTickListener(working);
            work = null;
            // land that went away has kept its old blocks
            if (Land.IsLoaded(Api.World.BlockAccessor, Foot!, Grove.Reach(Height))) from = 0;
            Save();
        }, WorkEvery);
    }

    HeartPlace Place(BlockPos foot) => ((BlockHeart)Block).PlaceAt((Pos.X - foot.X, Pos.Y - foot.Y, Pos.Z - foot.Z));

    // nothing the players see has changed
    void Save() => Api.World.BlockAccessor.GetChunkAtBlockPos(Pos)?.MarkModified();

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("seed", Seed);
        tree.SetInt("height", Height);
        tree.SetInt("from", from);
        tree.SetDouble("age", Age);
        tree.SetDouble("counted", counted);
        if (Foot != null) tree.SetBlockPos("foot", Foot);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
    {
        base.FromTreeAttributes(tree, worldAccessForResolve);
        Seed = tree.GetInt("seed");
        Height = tree.GetInt("height");
        from = tree.GetInt("from");
        Age = tree.GetDouble("age", Growth.AgeOf(Height));
        counted = tree.GetDouble("counted", worldAccessForResolve.Calendar?.TotalDays ?? 0);
        Foot = tree.GetBlockPos("foot");
        Leaves?.Follow(this);
    }
}
