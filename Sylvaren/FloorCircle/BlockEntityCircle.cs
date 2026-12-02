using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity
{
    CircleRenderer? renderer;
    readonly ItemStack?[] offerings = new ItemStack?[Layout.Places];

    public Circle Circle { get; private set; } = new();

    public IReadOnlyDictionary<int, string> Offered =>
        Enumerable.Range(0, Layout.Places).Where(p => offerings[p] != null).ToDictionary(p => p, p => offerings[p]!.Collectible.Code.ToString());

    public int? PlaceAt(BlockSelection selection)
    {
        double x = selection.Position.X + selection.HitPosition.X - (Pos.X - 1), z = selection.Position.Z + selection.HitPosition.Z - (Pos.Z - 1);
        return Layout.PlaceAt(x * 16, z * 16);
    }

    public void Offer(IPlayer player, ItemSlot hand, int place)
    {
        if (offerings[place] is { } laid)
        {
            if (!player.InventoryManager.TryGiveItemstack(laid)) Api.World.SpawnItemEntity(laid, Pos.ToVec3d().Add(0.5, 0.1, 0.5));
            offerings[place] = null;
        }
        else if (!hand.Empty && !Circle.FigureAt(place).IsEmpty)
        {
            offerings[place] = hand.TakeOut(1);
            hand.MarkDirty();
        }
        else return;
        MarkDirty(true);
    }

    public void Burn(IEnumerable<int> places)
    {
        foreach (int place in places) offerings[place] = null;
        MarkDirty(true);
    }

    public void DropLoose()
    {
        for (int place = 0; place < Layout.Places; place++)
            if (offerings[place] is { } laid && Circle.FigureAt(place).IsEmpty) Drop(place, laid);
    }

    void Drop(int place, ItemStack laid)
    {
        Api.World.SpawnItemEntity(laid, Pos.ToVec3d().Add(0.5, 0.1, 0.5));
        offerings[place] = null;
        MarkDirty(true);
    }

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api is not ICoreClientAPI capi) return;
        renderer = new CircleRenderer(capi, Pos);
        renderer.Update(Circle);
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetBytes("circle", Circle.ToBytes());
        for (int place = 0; place < Layout.Places; place++)
            if (offerings[place] is { } laid) tree.SetItemstack("offering" + place, laid);
            else tree.RemoveAttribute("offering" + place);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Circle = Circle.FromBytes(tree.GetBytes("circle") ?? []);
        for (int place = 0; place < Layout.Places; place++)
        {
            offerings[place] = tree.GetItemstack("offering" + place);
            offerings[place]?.ResolveBlockOrItem(worldForResolving);
        }
        if (Api is not ICoreClientAPI capi) return;
        renderer?.Update(Circle);
        capi.OpenedGuis.OfType<GuiDialogCircle>().FirstOrDefault(dialog => dialog.BlockEntityPosition == Pos)?.Refresh();
    }

    public override void OnReceivedClientPacket(IPlayer fromPlayer, int packetid, byte[] data)
    {
        base.OnReceivedClientPacket(fromPlayer, packetid, data);
        if (fromPlayer is IServerPlayer player) EditCircle.Receive(player, this, packetid, data);
    }

    public override void OnBlockBroken(IPlayer? byPlayer = null)
    {
        base.OnBlockBroken(byPlayer);
        for (int place = 0; place < Layout.Places; place++)
            if (offerings[place] is { } laid) Drop(place, laid);
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            if (offerings[place] is not { } laid) continue;
            MeshData mesh;
            if (laid.Class == EnumItemClass.Block) tesselator.TesselateBlock(laid.Block, out mesh);
            else tesselator.TesselateItem(laid.Item, out mesh);
            var (x, z) = Layout.PlaceCentre(place);
            mesh.Scale(new Vec3f(0.5f, 0, 0.5f), 0.4f, 0.4f, 0.4f);
            mesh.Translate((float)(x / 16 - 1.5), 0.01f, (float)(z / 16 - 1.5));
            mesher.AddMeshData(mesh);
        }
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
