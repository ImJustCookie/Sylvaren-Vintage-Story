using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity, ITexPositionSource
{
    CircleRenderer? renderer;
    readonly ItemStack?[] offerings = new ItemStack?[Layout.Places];
    readonly MeshData?[] offeringMeshes = new MeshData?[Layout.Places];
    Item? tesselating;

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
        UpdateMeshes(capi);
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
        UpdateMeshes(capi);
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
        foreach (var mesh in offeringMeshes)
            if (mesh != null) mesher.AddMeshData(mesh);
        return base.OnTesselation(mesher, tesselator);
    }

    // the terrain mesh needs item textures in the block atlas, like vanilla shelves
    void UpdateMeshes(ICoreClientAPI capi)
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            offeringMeshes[place] = null;
            if (offerings[place] is not { } laid) continue;
            MeshData mesh;
            tesselating = laid.Item;
            if (laid.Class == EnumItemClass.Block) capi.Tesselator.TesselateBlock(laid.Block, out mesh);
            else capi.Tesselator.TesselateItem(laid.Item, out mesh, this);
            var (x, z) = Layout.PlaceCentre(place);
            mesh.Scale(new Vec3f(0.5f, 0, 0.5f), 0.4f, 0.4f, 0.4f);
            mesh.Translate((float)(x / 16 - 1.5), 0.01f, (float)(z / 16 - 1.5));
            offeringMeshes[place] = mesh;
        }
    }

    public Size2i AtlasSize => ((ICoreClientAPI)Api).BlockTextureAtlas.Size;

    public TextureAtlasPosition? this[string textureCode]
    {
        get
        {
            var capi = (ICoreClientAPI)Api;
            var textures = tesselating?.Textures;
            var path = textures != null && (textures.TryGetValue(textureCode, out var texture) || textures.TryGetValue("all", out texture))
                ? texture.Baked?.BakedName ?? texture.Base
                : new AssetLocation(textureCode);
            if (capi.BlockTextureAtlas[path] is { } known) return known;
            var asset = capi.Assets.TryGet(path.Clone().WithPathPrefixOnce("textures/").WithPathAppendixOnce(".png"));
            if (asset == null) return null;
            capi.BlockTextureAtlas.GetOrInsertTexture(path, out _, out var inserted, () => asset.ToBitmap(capi));
            return inserted;
        }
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
