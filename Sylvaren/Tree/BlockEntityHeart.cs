using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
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

    // spent to heal, filled by its garden
    public double Magic { get; private set; }

    public float Fullness => (float)(Magic / Reserve.Most(Height));

    public HeartRunes Runes { get; } = new();

    // of the player bonded to it, empty when it is free
    public Figure Name { get; private set; }

    public BlockPos? Foot { get; private set; }

    public BlockFacing Side { get; private set; } = BlockFacing.NORTH;

    public int Width { get; private set; } = 1;

    public float[] Tint { get; private set; } = [1, 1, 1];

    public IEnumerable<BlockPos> Blocks => ((BlockHeart)Block).PlaceAt((0, 0, 0)).Blocks.Select(part => Pos.AddCopy(part.X, part.Y, part.Z));

    public bool IsFacedBy(Entity player) => ((BlockHeart)Block).PlaceAt((Pos.X, Pos.InternalY, Pos.Z)).IsFacedFrom(player.Pos.X, player.Pos.InternalY, player.Pos.Z);

    public Vec3d Middle => Blocks.Aggregate(new Vec3d(), (sum, part) => sum.Add((part.X + 0.5) / (Width * Width), (part.InternalY + 0.5) / (Width * Width), (part.Z + 0.5) / (Width * Width)));

    // the heart any of its blocks belongs to
    public static BlockEntityHeart? At(IWorldAccessor world, BlockPos pos)
    {
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
                for (int z = -2; z <= 2; z++)
                    if (world.BlockAccessor.GetBlockEntity(pos.AddCopy(x, y, z)) is BlockEntityHeart heart && heart.Blocks.Contains(pos)) return heart;
        return null;
    }

    // the bark looked at and the nearest of these trees, when it can be its own
    public static (BlockEntityHeart Heart, BarkFace Face)? BarkAt(IWorldAccessor world, BlockSelection? looked, IEnumerable<BlockEntityHeart> hearts)
    {
        if (looked is not { Face.IsHorizontal: true } || world.BlockAccessor.GetBlock(looked.Position) is not BlockAethornWood) return null;
        var pos = looked.Position;
        if (hearts.Where(heart => heart.IsWithinReach(pos)).MinBy(heart => heart.Foot!.HorDistanceSqTo(pos.X, pos.Z)) is not { Foot: { } foot } nearest) return null;
        return (nearest, new((pos.X - foot.X, pos.Y - foot.Y, pos.Z - foot.Z), looked.Face.Index));
    }

    public bool IsWithinReach(BlockPos pos) => Foot != null && Foot.HorDistanceSqTo(pos.X, pos.Z) <= Grove.Reach(Height) * Grove.Reach(Height);

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        Side = BlockFacing.FromCode(Block.Variant["side"]);
        Width = ((BlockHeart)Block).PlaceAt((0, 0, 0)).Width;
        if (api.Side == EnumAppSide.Server)
        {
            RegisterGameTickListener(_ => Tend(), WatchEvery);
            Felling?.Add(this);
            // freed while its land was away
            if (!Name.IsEmpty && Foot is { } foot && !api.ModLoader.GetModSystem<Bonds>().IsTaken(foot)) Name = default;
            return;
        }
        Tint = Block.Attributes["tints"][Block.Variant["color"]].AsArray<float>(Tint);
        Renderer?.Add(this);
        BarkRunes?.Add(this);
        Leaves?.Follow(this);
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        Felling?.Remove(this);
        Renderer?.Remove(this);
        BarkRunes?.Remove(this);
        Leaves?.Leave(this);
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        Felling?.Remove(this);
        Renderer?.Remove(this);
        BarkRunes?.Remove(this);
        // once its leaves are gone
        if (Leaves is { } leaves) Api.Event.RegisterCallback(_ => leaves.Leave(this), 20000);
        if (isMoving || Api is not ICoreServerAPI server || Foot is not { } foot) return;
        var middle = Middle;
        server.Network.GetChannel(SylvarenModSystem.Channel).BroadcastPacket(new HeartBroken
        {
            X = foot.X,
            Y = foot.Y,
            Z = foot.Z,
            Height = Height,
            AtX = middle.X,
            AtY = middle.Y,
            AtZ = middle.Z,
            Side = Side.Index,
            Width = Width,
            Color = Block.Variant["color"],
        });
        Api.ModLoader.GetModSystem<Bonds>().Died(foot);
        Api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/treefell"), Pos.X, Pos.Y, Pos.Z, null, 0.6f, 64);
        foreach (int height in (int[])[Height, from])
            if (height > 0) Api.ModLoader.GetModSystem<DyingTrees>().Add(Seed, height, Block.Variant["color"], foot);
    }

    Felling? Felling => Api?.Side == EnumAppSide.Server ? Api.ModLoader.GetModSystem<Felling>() : null;

    HeartRenderer? Renderer => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<HeartRenderer>() : null;

    RuneRenderer? BarkRunes => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<RuneRenderer>() : null;

    WorldScript? Script => Api?.ModLoader.GetModSystem<SylvarenModSystem>().Script;

    LeafTint? Leaves => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<LeafTint>() : null;

    internal void Begin(int seed, int height, BlockPos foot, Shape shape)
    {
        (Seed, Height, Foot, from) = (seed, height, foot.Copy(), height);
        (Age, counted) = (Growth.AgeOf(height), Api.World.Calendar.TotalDays);
        Magic = Reserve.Most(height) * Reserve.Planted;
        MarkDirty();
        Work(shape.Rest);
    }

    // made with the land, before there is a world around it
    internal void BeWild(int seed, int height, BlockPos foot, double today) =>
        (Seed, Height, Foot, Age, counted, Magic) = (seed, height, foot.Copy(), Growth.AgeOf(height), today, Reserve.Most(height));

    void GoOnFrom(BlockEntityHeart before, int height, Shape shape)
    {
        (Seed, Height, Foot, from) = (before.Seed, height, before.Foot, before.Height);
        (Age, counted, Magic) = (before.Age, before.counted, before.Magic);
        Name = before.Name;
        Runes.Take(before.Runes, shape.Bark);
        MarkDirty();
        Work(shape.Rest);
    }

    public Grove Count()
    {
        var garden = Garden.Around(Api.World, Foot!, Height);
        Runes.Count(garden);
        return garden;
    }

    // of what fills the reserve, 0 to 1
    public double Share => Reserve.Share(Runes.Lit, Runes.Points, Height);

    public void Carve(BarkFace face, Figure figure)
    {
        if (Script is not { } script || Foot == null) return;
        Runes.Set(face, figure);
        Runes.Read(script, IsBark);
        Count();
        MarkDirty();
    }

    public void BeNamed(Figure name)
    {
        Name = name;
        MarkDirty();
    }

    public void SetMagic(double magic)
    {
        Magic = Math.Clamp(magic, 0, Reserve.Most(Height));
        MarkDirty();
    }

    // the middle of a rune
    public Vec3d MiddleOf(BarkFace face) =>
        Foot!.ToVec3d().Add(face.At.X + 0.5 + face.Facing.X * 0.5, face.At.Y + 0.5, face.At.Z + 0.5 + face.Facing.Z * 0.5);

    public bool IsBark(BarkFace face) => Api.World.BlockAccessor.GetBlock(Foot!.AddCopy(face.At.X, face.At.Y, face.At.Z)) is BlockAethornWood;

    public override void OnReceivedClientPacket(IPlayer fromPlayer, int packetid, byte[] data)
    {
        if (packetid == CarveRune.Packet && Foot != null && fromPlayer is IServerPlayer player) CarveRune.Receive(player, this, data);
        else base.OnReceivedClientPacket(fromPlayer, packetid, data);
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
            var garden = Count();
            if (Script is { } script) Runes.Read(script, IsBark);
            Magic = Reserve.After(Magic, Math.Max(0, days), Share, Height);
            int most = Math.Max(LeastHealed, shape.Size / HealShare) * (int)Math.Clamp(days, 1, HealShare);
            // a wounded tree does not get older
            if (shape.Rest.Count <= most) GetOlder(Math.Max(0, days) / Api.World.Calendar.DaysPerMonth, garden);
            if (!isShaping) Heal(shape, most);
            MarkDirty();
        });
    }

    void Heal(Shape shape, int most)
    {
        double cost = Reserve.CostOf(Height, shape.Size);
        int healed = Math.Min(Math.Min(most, shape.Rest.Count), (int)(Magic / cost));
        Magic -= healed * cost;
        if (healed > 0) Work(shape.Rest.Take(healed));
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
        Planting.SetTrunk(Api.World, Foot!, shape).GoOnFrom(this, height, shape);
    }

    void Find(int height, int before, HeartPlace? heart, System.Action<Shape> then)
    {
        isShaping = true;
        Shape.Find(Api, new AethornBlocks(Api.World, Block.Variant["color"]), Foot!, Seed, height, before, heart, (Side.Normali.X, 0, Side.Normali.Z), shape =>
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
        tree.SetDouble("magic", Magic);
        tree.SetInt("name", Name.Strokes);
        tree.SetInt("namemarks", unchecked((int)Name.Marks));
        Runes.Save(tree);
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
        Magic = tree.GetDouble("magic", Reserve.Most(Height));
        Name = new((ushort)tree.GetInt("name"), (uint)tree.GetInt("namemarks"));
        Runes.Load(tree);
        Foot = tree.GetBlockPos("foot");
        Leaves?.Follow(this);
    }
}
