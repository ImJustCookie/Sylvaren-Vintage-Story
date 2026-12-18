using System.Linq;
using Sylvaren.Core.Chalk;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace Sylvaren.Chalk;

// kept from empty to dry, so the mold remembers its paste and gives the matching sticks
public class BlockEntityChalkMold : BlockEntity
{
    // as bright as temporal paste in a bucket
    const int Glow = 160;
    const double Wet = 0.5;
    const int ShadeSteps = 8;
    int shaded = -1;

    double wetSince;
    TextureAtlasPosition? fillTexture;

    public int Filled { get; private set; }

    public int PouredThisHold { get; set; }

    public ChalkInk Ink { get; private set; }

    string State => Block.Variant["type"];

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api.Side == EnumAppSide.Server) RegisterGameTickListener(_ => Dry(), 3000);
        else RegisterGameTickListener(_ =>
        {
            if (State == "wet" && Shade != shaded) ((ICoreClientAPI)api).World.BlockAccessor.MarkBlockDirty(Pos);
        }, 5000);
    }

    public bool Takes(ChalkInk ink) => Filled == 0 || ink == Ink;

    public int FillSlot(ChalkInk ink)
    {
        Ink = ink;
        Filled++;
        MarkDirty(true);
        return Filled;
    }

    public void Become(string state)
    {
        if (state == "wet") wetSince = Api.World.Calendar.TotalHours;
        if (state == "empty") (Filled, Ink) = (0, default);
        Api.World.BlockAccessor.ExchangeBlock(Api.World.GetBlock(Block.CodeWithVariant("type", state))!.Id, Pos);
        MarkDirty(true);
    }

    double Dried => GameMath.Clamp((Api.World.Calendar.TotalHours - wetSince) / Block.Attributes["dryHours"].AsDouble(2), 0, 1);

    void Dry()
    {
        if (State == "wet" && Dried >= 1) Become("dry");
    }

    public override void OnExchanged(Block block)
    {
        base.OnExchanged(block);
        fillTexture = null;
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("filled", Filled);
        tree.SetInt("ink", Ink.ToByte());
        tree.SetDouble("wetSince", wetSince);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        Filled = tree.GetInt("filled");
        Ink = ChalkInk.FromByte((byte)tree.GetInt("ink")) ?? default;
        wetSince = tree.GetDouble("wetSince");
        fillTexture = null;
        if (Api is ICoreClientAPI capi) capi.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
    {
        if (Filled == 0 || Api is not ICoreClientAPI capi) return false;
        var shape = ObjectCacheUtil.GetOrCreate(capi, "sylvaren-chalkmold", () => Shape.TryGet(capi, "sylvaren:shapes/block/chalkmold.json")!).Clone();
        var fill = shape.Elements.First(e => e.Name == "Fill");
        fill.Children = fill.Children!.Take(Filled).ToArray();
        shape.Elements = [fill];
        fillTexture ??= Atlas(capi, FillTexture());
        tesselator.TesselateShape("chalkmold", shape, out var mesh, new FillSource(tesselator.GetTextureSource(Block), fillTexture), null, Ink.Magic ? Glow : 0);
        // wet chalk is dark and lightens as it sets
        shaded = Shade;
        if (State == "wet") Darken(mesh, (float)(Wet + (1 - Wet) * shaded / ShadeSteps));
        mesher.AddMeshData(mesh);
        return false;
    }

    int Shade => (int)(Dried * ShadeSteps);

    static void Darken(MeshData mesh, float by)
    {
        for (int i = 0; i < mesh.VerticesCount * 4; i++)
        {
            if (i % 4 != 3) mesh.Rgba[i] = (byte)(mesh.Rgba[i] * by);
        }
    }

    // paste while pouring, then the sticks' own look as it sets
    CompositeTexture FillTexture() => State != "empty"
        ? Api.World.GetItem(ChalkStick.Code(ChalkStick.Stick, Ink))!.Textures["chalkstick"]
        : BlockLiquidContainerBase.GetContainableProps(new ItemStack(Api.World.GetItem(ChalkStick.Code(ChalkStick.Paste, Ink))))!.Texture;

    static TextureAtlasPosition Atlas(ICoreClientAPI capi, CompositeTexture texture)
    {
        texture.Bake(capi.Assets);
        capi.BlockTextureAtlas.GetOrInsertTexture(texture.Baked.BakedName, out _, out var position);
        return position;
    }

    sealed class FillSource(ITexPositionSource block, TextureAtlasPosition fill) : ITexPositionSource
    {
        public TextureAtlasPosition this[string textureCode] => textureCode == "fill" ? fill : block[textureCode]!;

        public Size2i AtlasSize => block.AtlasSize!;
    }
}
