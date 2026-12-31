using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Tree;

public class BlockEntityHeart : BlockEntity
{
    const int TendEvery = 30000, FollowAfterLeavesFade = 20000;

    readonly HeartGrowth growth;

    public BlockEntityHeart() => growth = new(this);

    public int Seed { get; private set; }

    public int Height { get; private set; }

    public bool IsWhole => growth.UnfinishedFrom == 0;

    public double Magic => growth.Magic;

    public Supply Supply => growth.Supply;

    public float Fullness => (float)(Magic / Reserve.Most(Height));

    public HeartRunes Runes { get; } = new();

    public Figure Name { get; private set; }

    public BlockPos? Foot { get; private set; }

    public BlockFacing Side { get; private set; } = BlockFacing.NORTH;

    public int Width { get; private set; } = 1;

    public float[] Tint { get; private set; } = [1, 1, 1];

    public IEnumerable<BlockPos> Blocks => ((BlockHeart)Block).PlaceAt((0, 0, 0)).Blocks.Select(part => Pos.AddCopy(part.X, part.Y, part.Z));

    public bool IsFacedBy(Entity player) => ((BlockHeart)Block).PlaceAt((Pos.X, Pos.InternalY, Pos.Z)).IsFacedFrom(player.Pos.X, player.Pos.InternalY, player.Pos.Z);

    public Vec3d Middle => Blocks.Aggregate(new Vec3d(), (sum, part) => sum.Add((part.X + 0.5) / (Width * Width), (part.InternalY + 0.5) / (Width * Width), (part.Z + 0.5) / (Width * Width)));

    public static BlockEntityHeart? OwnerOf(IWorldAccessor world, BlockPos pos)
    {
        for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
                for (int z = -2; z <= 2; z++)
                    if (world.BlockAccessor.GetBlockEntity(pos.AddCopy(x, y, z)) is BlockEntityHeart heart && heart.Blocks.Contains(pos)) return heart;
        return null;
    }

    public static (BlockEntityHeart Heart, BarkFace Face)? NearestBarkAt(IWorldAccessor world, BlockSelection? looked, IEnumerable<BlockEntityHeart> hearts)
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
            RegisterGameTickListener(_ => growth.Tend(), TendEvery);
            Felling?.Add(this);
            if (Foot is { } foot && Bonds?.SupplyWhileAway(foot) is { } supply && supply.Day >= Supply.Day) growth.Supply = supply;
            if (!Name.IsEmpty && Foot is { } own && Bonds?.IsTaken(own) == false) Name = default;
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
        Bonds?.Remember(this);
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
        if (Leaves is { } leaves) Api.Event.RegisterCallback(_ => leaves.Leave(this), FollowAfterLeavesFade);
        if (growth.IsMovingHeart || Api is not ICoreServerAPI server || Foot is not { } foot) return;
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
        Bonds?.Died(foot);
        Api.World.PlaySoundAt(new AssetLocation("game:sounds/effect/treefell"), Pos.X, Pos.Y, Pos.Z, null, 0.6f, 64);
        foreach (int height in (int[])[Height, growth.UnfinishedFrom])
            if (height > 0) Api.ModLoader.GetModSystem<DyingTrees>().Add(Seed, height, Block.Variant["color"], foot);
    }

    Felling? Felling => Api?.Side == EnumAppSide.Server ? Api.ModLoader.GetModSystem<Felling>() : null;

    Bonds? Bonds => Api?.Side == EnumAppSide.Server ? Api.ModLoader.GetModSystem<Bonds>() : null;

    HeartRenderer? Renderer => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<HeartRenderer>() : null;

    RuneRenderer? BarkRunes => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<RuneRenderer>() : null;

    WorldScript? Script => Api?.ModLoader.GetModSystem<SylvarenModSystem>().Script;

    LeafTint? Leaves => Api?.Side == EnumAppSide.Client ? Api.ModLoader.GetModSystem<LeafTint>() : null;

    internal void BePlanted(int seed, int height, BlockPos foot, Shape shape)
    {
        (Seed, Height, Foot) = (seed, height, foot.Copy());
        growth.Plant(shape);
    }

    internal void BeWild(int seed, int height, BlockPos foot, double today)
    {
        (Seed, Height, Foot) = (seed, height, foot.Copy());
        growth.BeWhole(today);
    }

    internal void GoOnFrom(BlockEntityHeart before, int height, Shape shape)
    {
        (Seed, Height, Foot, Name) = (before.Seed, height, before.Foot, before.Name);
        Runes.MoveFrom(before.Runes, shape.Bark);
        growth.GoOnFrom(before.growth, before.Height, shape);
    }

    internal HeartPlace Place => ((BlockHeart)Block).PlaceAt((Pos.X - Foot!.X, Pos.Y - Foot.Y, Pos.Z - Foot.Z));

    public Grove CountGarden()
    {
        var garden = Garden.Around(Api.World, Foot!, Height);
        Runes.Count(garden);
        return garden;
    }

    internal void ReadRunes()
    {
        if (Script is { } script) Runes.Read(script, IsBark);
    }

    public double LitShare => Reserve.LitShare(Runes.Lit, Runes.Points, Height);

    public void Carve(BarkFace face, Figure figure)
    {
        if (Script == null || Foot == null) return;
        var lit = Runes.Lit.ToList();
        Runes.Set(face, figure);
        ReadRunes();
        if (Runes.Lit.Except(lit).Any()) CountGarden();
        MarkDirty();
    }

    public bool Spend(double magic)
    {
        if (Supply.On(Api.World.Calendar.TotalDays).Without(magic) is not { } left) return false;
        growth.Supply = left;
        MarkDirty();
        return true;
    }

    public void BeNamed(Figure name)
    {
        Name = name;
        MarkDirty();
    }

    public Vec3d MiddleOfRune(BarkFace face) =>
        Foot!.ToVec3d().Add(face.At.X + 0.5 + face.Facing.X * 0.5, face.At.Y + 0.5, face.At.Z + 0.5 + face.Facing.Z * 0.5);

    public bool IsBark(BarkFace face) => Api.World.BlockAccessor.GetBlock(Foot!.AddCopy(face.At.X, face.At.Y, face.At.Z)) is BlockAethornWood;

    public override void OnReceivedClientPacket(IPlayer fromPlayer, int packetid, byte[] data)
    {
        if (packetid == CarveRune.Packet && Foot != null && fromPlayer is IServerPlayer player) CarveRune.Receive(player, this, data);
        else base.OnReceivedClientPacket(fromPlayer, packetid, data);
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("seed", Seed);
        tree.SetInt("height", Height);
        growth.Save(tree);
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
        growth.Load(tree, worldAccessForResolve);
        Name = new((ushort)tree.GetInt("name"), (uint)tree.GetInt("namemarks"));
        Runes.Load(tree);
        Foot = tree.GetBlockPos("foot");
        Leaves?.Follow(this);
    }
}
