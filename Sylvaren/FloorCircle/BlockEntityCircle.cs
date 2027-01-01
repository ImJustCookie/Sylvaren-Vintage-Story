using Sylvaren.Chalk;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Tree;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity
{
    const double Approach = 3;

    CircleRenderer? renderer;
    CircleSparks? sparks;
    (double From, double To)? traced;
    HashSet<string>? present;

    public BlockEntityCircle() => (Offerings, Light) = (new(this), new(this));

    public Circle Circle { get; private set; } = new();

    public bool Kindling { get; private set; }

    public string EmberColour { get; private set; } = "";

    public bool EmberDies { get; private set; }

    public void Ignite(string colour, bool dies)
    {
        (Kindling, EmberColour, EmberDies) = (true, colour, dies);
        MarkDirty(true);
    }

    public void PutOut()
    {
        Kindling = false;
        MarkDirty(true);
    }

    public Offerings Offerings { get; }

    public BlockLight Light { get; }

    public void Relight() => Light.Set(ChalkLight.HsvOf(Api.World, (Circle.BorderInk, ChalkGlow.LevelOfCircle)));

    public int? PlaceAt(BlockSelection selection)
    {
        var (x, z) = GridAt(selection);
        return Layout.PlaceAt(x, z);
    }

    public (double X, double Z) GridAt(BlockSelection selection) =>
        ((selection.Position.X + selection.HitPosition.X - (Pos.X - 1)) * Layout.VoxelsPerBlock, (selection.Position.Z + selection.HitPosition.Z - (Pos.Z - 1)) * Layout.VoxelsPerBlock);

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        RegisterDelayedCallback(_ => Relight(), 0);
        if (api.Side == EnumAppSide.Server)
        {
            Kindling = false;
            RegisterGameTickListener(_ => CastOnWhoeverArrives(), 250);
        }
        if (api is not ICoreClientAPI capi) return;
        renderer = new CircleRenderer(capi, Pos);
        sparks = new CircleSparks(capi, this);
        sparks.Update();
        Redraw();
        if (Kindling) Burn(capi);
        Offerings.Tesselate(capi);
    }

    public void Preview((double From, double To)? stroke)
    {
        traced = stroke;
        Redraw();
    }

    void Redraw() => renderer?.Update(Circle, View);

    CircleView View => new(null, null, 0, false, default, false, traced, Kindling);

    void Burn(ICoreClientAPI capi) => renderer?.Ignite(Circle, View, BlockHeart.TintOf(capi.World, EmberColour), EmberDies);

    double? DistanceTo(Entity entity)
    {
        if (entity.Pos.Y < Pos.Y - 0.5 || entity.Pos.Y > Pos.Y + 2) return null;
        double x = Math.Max(Math.Abs(entity.Pos.X - Pos.X - 0.5) - 1.5, 0), z = Math.Max(Math.Abs(entity.Pos.Z - Pos.Z - 0.5) - 1.5, 0);
        return Math.Sqrt(x * x + z * z);
    }

    bool Triggers(IPlayer player) => player.Entity is { } entity && DistanceTo(entity) is { } far && (Circle.Trigger == Trigger.Step ? far == 0 : far > 0 && far <= Approach);

    void CastOnWhoeverArrives()
    {
        if (!Circle.Armed)
        {
            present = null;
            return;
        }
        var now = Api.World.AllOnlinePlayers.Where(Triggers).Select(player => player.PlayerUID).ToHashSet();
        var arrived = now.Except(present ?? now).FirstOrDefault();
        present = now;
        if (arrived != null && Circle.Trigger != Trigger.Now) Release.Cast(Api, this, Api.World.PlayerByUid(arrived));
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetBytes("circle", Circle.ToBytes());
        tree.SetBool("kindling", Kindling);
        tree.SetString("embercolour", EmberColour);
        tree.SetBool("emberdies", EmberDies);
        Offerings.Save(tree);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Circle = Circle.FromBytes(tree.GetBytes("circle") ?? []);
        bool wasKindling = Kindling;
        (Kindling, EmberColour, EmberDies) = (tree.GetBool("kindling"), tree.GetString("embercolour", ""), tree.GetBool("emberdies"));
        Offerings.Load(tree, worldForResolving);
        if (Api is not ICoreClientAPI capi) return;
        sparks?.Update();
        if (renderer != null) Relight();
        if (Kindling) traced = null;
        else renderer?.PutOut();
        Redraw();
        if (Kindling && !wasKindling) Burn(capi);
        Offerings.Tesselate(capi);
        capi.OpenedGuis.OfType<GuiDialogCircle>().FirstOrDefault(dialog => dialog.BlockEntityPosition == Pos)?.Refresh();
    }

    public override void OnReceivedClientPacket(IPlayer fromPlayer, int packetid, byte[] data)
    {
        base.OnReceivedClientPacket(fromPlayer, packetid, data);
        if (fromPlayer is not IServerPlayer player || !Api.World.Claims.TryAccess(player, Pos, EnumBlockAccessFlags.BuildOrBreak)) return;
        if (packetid is Kindle.Close or Kindle.Open) Kindle.Receive(player, this, packetid);
        else EditCircle.Receive(player, this, packetid, data);
    }

    public override void OnBlockBroken(IPlayer? byPlayer = null)
    {
        base.OnBlockBroken(byPlayer);
        Offerings.DropAll();
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        Offerings.AddTo(mesher);
        return base.OnTesselation(mesher, tesselator);
    }

    public override void OnBlockRemoved()
    {
        base.OnBlockRemoved();
        renderer?.Dispose();
    }

    public override void OnBlockUnloaded()
    {
        base.OnBlockUnloaded();
        renderer?.Dispose();
    }

    public static BlockEntityCircle? At(IWorldAccessor world, BlockPos clicked)
    {
        string path = world.BlockAccessor.GetBlock(clicked).Code?.Path ?? "";
        if (path != "circle" && !path.StartsWith("multiblock-")) return null;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (world.BlockAccessor.GetBlockEntity<BlockEntityCircle>(clicked.AddCopy(dx, 0, dz)) is { } circle) return circle;
        return null;
    }
}
