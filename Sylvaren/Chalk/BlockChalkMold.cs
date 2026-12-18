using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Sylvaren.Chalk;

public class BlockChalkMold : Block
{
    const int Slots = 8;
    const float SlotLitres = 0.25f, SlotSeconds = 0.25f;

    public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
        if (Variant["type"] == "empty" && Paste(slot) is { } paste && Mold(world, blockSel) is { } mold)
        {
            ((BlockLiquidContainerBase)slot.Itemstack!.Collectible).DoLiquidMovedEffects(byPlayer, paste, ItemsPerSlot(paste) * (Slots - mold.Filled), BlockLiquidContainerBase.EnumLiquidDirection.Pour);
            mold.PouredThisHold = 0;
            return true;
        }
        if (Variant["type"] == "dry" && slot.Empty) return TakeSticks(world, byPlayer, blockSel.Position);
        return base.OnBlockInteractStart(world, byPlayer, blockSel);
    }

    public override bool OnBlockInteractStep(float secondsUsed, IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (Variant["type"] != "empty" || Mold(world, blockSel) is not { } mold) return false;
        if (secondsUsed < mold.PouredThisHold * SlotSeconds) return true;
        var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
        if (Paste(slot) is not { } paste) return false;

        mold.PouredThisHold++;
        if (world.Side != EnumAppSide.Server) return true;
        var bucket = (BlockLiquidContainerBase)slot.Itemstack!.Collectible;
        int amount = ItemsPerSlot(paste);
        bucket.SplitStackAndPerformAction(byPlayer.Entity, slot, stack =>
        {
            bucket.TryTakeContent(stack, amount);
            return amount;
        });
        slot.MarkDirty();
        if (mold.FillSlot() < Slots) return true;
        Become(world, blockSel.Position, "wet");
        return false;
    }

    static BlockEntityChalkMold? Mold(IWorldAccessor world, BlockSelection blockSel) => world.BlockAccessor.GetBlockEntity<BlockEntityChalkMold>(blockSel.Position);

    static ItemStack? Paste(ItemSlot slot) =>
        slot.Itemstack?.Collectible is BlockLiquidContainerBase bucket
        && bucket.GetContent(slot.Itemstack) is { } paste
        && paste.Collectible.Code == new AssetLocation("sylvaren", "chalkpasteportion-plain-white")
        && paste.StackSize >= ItemsPerSlot(paste) ? paste : null;

    static int ItemsPerSlot(ItemStack paste) => (int)(SlotLitres * BlockLiquidContainerBase.GetContainableProps(paste)!.ItemsPerLitre);

    bool TakeSticks(IWorldAccessor world, IPlayer byPlayer, BlockPos pos)
    {
        if (world.Side != EnumAppSide.Server) return true;
        var sticks = new ItemStack(world.GetItem(new AssetLocation("sylvaren", "chalkstick-plain-white")), Slots);
        byPlayer.InventoryManager.TryGiveItemstack(sticks, true);
        if (sticks.StackSize > 0) world.SpawnItemEntity(sticks, pos.ToVec3d().Add(0.5, 0.2, 0.5));
        Become(world, pos, "empty");
        return true;
    }

    void Become(IWorldAccessor world, BlockPos pos, string type) => world.BlockAccessor.SetBlock(world.GetBlock(CodeWithVariant("type", type))!.Id, pos);
}
