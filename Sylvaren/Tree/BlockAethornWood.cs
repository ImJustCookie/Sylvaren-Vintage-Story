using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace Sylvaren.Tree;

public class BlockAethornWood : Block
{
    // where bare wood meets the bark around it, as on top
    public override void OnCollectTextures(ICoreAPI api, ITextureLocationDictionary textureDict)
    {
        foreach (var side in BlockFacing.HORIZONTALS.Where(side => Variant[side.Code] == "wood"))
        {
            var right = BlockFacing.FromNormal(new Vec3i(side.Normali.Z, 0, -side.Normali.X));
            var edge = new AssetLocation("sylvaren", $"block/aethorn/edge/{Variant["up"]}-{Variant[right.Code]}-{Variant["down"]}-{Variant[right.Opposite.Code]}");
            Textures[side.Code].BlendedOverlays = [.. Textures[side.Code].BlendedOverlays ?? [], new BlendedOverlayTexture { Base = edge }];
        }
        base.OnCollectTextures(api, textureDict);
    }

    public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
    {
        bool isFelled = world.Side == EnumAppSide.Server && byPlayer?.InventoryManager?.ActiveTool == EnumTool.Axe;
        if (isFelled) world.Api.ModLoader.GetModSystem<Felling>().Cut(pos, byPlayer!.WorldData.CurrentGameMode != EnumGameMode.Creative);
        base.OnBlockBroken(world, pos, byPlayer, isFelled ? 0 : dropQuantityMultiplier);
    }

    public override WorldInteraction[] GetPlacedBlockInteractionHelp(IWorldAccessor world, BlockSelection selection, IPlayer forPlayer)
    {
        var help = base.GetPlacedBlockInteractionHelp(world, selection, forPlayer);
        if (world.Api.ModLoader.GetModSystem<RuneRenderer>()?.BarkAt(selection) is not var (heart, face)) return help;
        var chisels = ObjectCacheUtil.GetOrCreate(world.Api, "sylvaren:chisels", () => world.Items.Where(item => item.Tool == EnumTool.Chisel).Select(item => new ItemStack(item)).ToArray());
        help = help.Append(new WorldInteraction { ActionLangCode = "sylvaren:blockhelp-carve", MouseButton = EnumMouseButton.Right, Itemstacks = chisels });
        return heart.Runes[face].IsEmpty ? help
            : help.Append(new WorldInteraction { ActionLangCode = "sylvaren:blockhelp-plane", MouseButton = EnumMouseButton.Left, Itemstacks = chisels });
    }
}
