using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace Sylvaren.FloorCircle;

public sealed class Offerings(BlockEntityCircle entity) : ITexPositionSource
{
    readonly ItemStack?[] laid = new ItemStack?[Layout.Places];
    readonly MeshData?[] meshes = new MeshData?[Layout.Places];
    Item? tesselating;

    public IReadOnlyDictionary<int, string> Codes =>
        Enumerable.Range(0, Layout.Places).Where(place => laid[place] != null).ToDictionary(place => place, place => laid[place]!.Collectible.Code.ToString());

    public void LayOrTakeBack(IPlayer player, ItemSlot hand, int place)
    {
        if (laid[place] is { } back)
        {
            if (!player.InventoryManager.TryGiveItemstack(back)) Spawn(back);
            laid[place] = null;
        }
        else if (!hand.Empty && !entity.Circle.FigureAt(place).IsEmpty && !Spell.WornOut(entity.Circle))
        {
            laid[place] = hand.TakeOut(1);
            hand.MarkDirty();
        }
        else return;
        entity.MarkDirty(true);
    }

    public void Burn(IEnumerable<int> places)
    {
        foreach (int place in places) laid[place] = null;
        entity.MarkDirty(true);
    }

    public void Move(int from, int to) => (laid[from], laid[to]) = (laid[to], laid[from]);

    public void DropWithoutRune() => Drop(place => entity.Circle.FigureAt(place).IsEmpty);

    public void DropAll() => Drop(_ => true);

    void Drop(Predicate<int> isDropped)
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            if (laid[place] is not { } dropped || !isDropped(place)) continue;
            Spawn(dropped);
            laid[place] = null;
            entity.MarkDirty(true);
        }
    }

    void Spawn(ItemStack stack) => entity.Api.World.SpawnItemEntity(stack, entity.Pos.ToVec3d().Add(0.5, 0.1, 0.5));

    public void Save(ITreeAttribute tree)
    {
        for (int place = 0; place < Layout.Places; place++)
            if (laid[place] is { } stack) tree.SetItemstack("offering" + place, stack);
            else tree.RemoveAttribute("offering" + place);
    }

    public void Load(ITreeAttribute tree, IWorldAccessor world)
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            laid[place] = tree.GetItemstack("offering" + place);
            laid[place]?.ResolveBlockOrItem(world);
        }
    }

    public void AddTo(ITerrainMeshPool mesher)
    {
        foreach (var mesh in meshes)
            if (mesh != null) mesher.AddMeshData(mesh);
    }

    public void Tesselate(ICoreClientAPI capi)
    {
        for (int place = 0; place < Layout.Places; place++)
        {
            meshes[place] = null;
            if (laid[place] is not { } stack) continue;
            MeshData mesh;
            tesselating = stack.Item;
            if (stack.Class == EnumItemClass.Block) capi.Tesselator.TesselateBlock(stack.Block, out mesh);
            else capi.Tesselator.TesselateItem(stack.Item, out mesh, this);
            var (x, z) = Layout.PlaceCentre(place);
            mesh.Scale(new Vec3f(0.5f, 0, 0.5f), 0.4f, 0.4f, 0.4f);
            mesh.Translate((float)(x / 16 - 1.5), 0.01f, (float)(z / 16 - 1.5));
            meshes[place] = mesh;
        }
    }

    public Size2i AtlasSize => ((ICoreClientAPI)entity.Api).BlockTextureAtlas.Size;

    public TextureAtlasPosition? this[string textureCode]
    {
        get
        {
            var capi = (ICoreClientAPI)entity.Api;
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
}
