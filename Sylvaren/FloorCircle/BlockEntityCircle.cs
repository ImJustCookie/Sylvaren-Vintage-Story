using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class BlockEntityCircle : BlockEntity, ITexPositionSource
{
    const double Approach = 3;

    CircleRenderer? renderer;
    HashSet<string> present = [];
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
        else if (!hand.Empty && !Circle.FigureAt(place).IsEmpty && !Spell.WornOut(Circle))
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
        if (api.Side == EnumAppSide.Server) RegisterGameTickListener(_ => Watch(), 250);
        if (api is not ICoreClientAPI capi) return;
        RegisterGameTickListener(_ => Shimmer(), 400);
        renderer = new CircleRenderer(capi, Pos);
        renderer.Update(Circle);
        UpdateMeshes(capi);
    }

    // fires on whoever comes in, never on someone already there when it was armed
    void Watch()
    {
        var now = new HashSet<string>();
        foreach (var player in Api.World.AllOnlinePlayers)
        {
            if (player.Entity is not { } entity) continue;
            double dy = entity.Pos.Y - Pos.Y;
            if (dy < -0.5 || dy > 2) continue;
            double ox = Math.Max(Math.Abs(entity.Pos.X - Pos.X - 0.5) - 1.5, 0), oz = Math.Max(Math.Abs(entity.Pos.Z - Pos.Z - 0.5) - 1.5, 0);
            bool on = ox == 0 && oz == 0;
            if (Circle.Trigger == Trigger.Step ? on : !on && Math.Sqrt(ox * ox + oz * oz) <= Approach) now.Add(player.PlayerUID);
        }
        var arrived = now.Except(present).FirstOrDefault();
        present = now;
        if (Circle.Armed && arrived != null && Circle.Trigger != Trigger.Now) Ritual.Release.Cast(Api, this, Api.World.PlayerByUid(arrived));
    }

    void Shimmer()
    {
        if (!Circle.Armed) return;
        var motes = new SimpleParticleProperties(2, 4, ColorUtil.ToRgba(255, 0, 255, 255), Pos.ToVec3d().Add(-1, 0.05, -1), Pos.ToVec3d().Add(2, 0.1, 2),
            new Vec3f(0, 0.05f, 0), new Vec3f(0, 0.25f, 0), 1.5f, -0.02f, 0.15f, 0.3f);
        Api.World.SpawnParticles(motes);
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
