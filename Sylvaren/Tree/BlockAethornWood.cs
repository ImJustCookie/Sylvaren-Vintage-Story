using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Tree;

public class BlockAethornWood : Block
{
    public override void OnBlockBroken(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
    {
        bool isFelled = world.Side == EnumAppSide.Server && byPlayer?.InventoryManager?.ActiveTool == EnumTool.Axe;
        if (isFelled) world.Api.ModLoader.GetModSystem<Felling>().Cut(pos, byPlayer!.WorldData.CurrentGameMode != EnumGameMode.Creative);
        base.OnBlockBroken(world, pos, byPlayer, isFelled ? 0 : dropQuantityMultiplier);
    }
}
