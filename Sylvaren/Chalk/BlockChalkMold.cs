using System.Linq;
using Sylvaren.Core.Chalk;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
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
        if (Variant["type"] == "empty" && Paste(slot) is var (paste, ink) && Mold(world, blockSel) is { } mold)
        {
            if (!mold.Takes(ink))
            {
                (world.Api as ICoreClientAPI)?.TriggerIngameError(this, "otherpaste", Lang.Get("sylvaren:chalkmold-otherpaste"));
                return false;
            }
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
        if (Paste(slot) is not var (paste, ink) || !mold.Takes(ink)) return false;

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
        if (mold.FillSlot(ink) < Slots) return true;
        mold.Become("wet");
        return false;
    }

    public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1)
    {
        var drops = base.GetDrops(world, pos, byPlayer, dropQuantityMultiplier);
        return Variant["type"] == "dry" ? [.. drops, .. Sticks(world, pos)] : drops;
    }

    static BlockEntityChalkMold? Mold(IWorldAccessor world, BlockSelection blockSel) => world.BlockAccessor.GetBlockEntity<BlockEntityChalkMold>(blockSel.Position);

    static (ItemStack Paste, ChalkInk Ink)? Paste(ItemSlot slot) =>
        slot.Itemstack?.Collectible is BlockLiquidContainerBase bucket
        && bucket.GetContent(slot.Itemstack) is { } paste
        && ChalkStick.InkOf(paste.Collectible, ChalkStick.Paste) is { } ink
        && paste.StackSize >= ItemsPerSlot(paste) ? (paste, ink) : null;

    static int ItemsPerSlot(ItemStack paste) => (int)(SlotLitres * BlockLiquidContainerBase.GetContainableProps(paste)!.ItemsPerLitre);

    // molds dried before they remembered their paste give plain white
    static ItemStack[] Sticks(IWorldAccessor world, BlockPos pos)
    {
        var stick = world.GetItem(ChalkStick.Code(ChalkStick.Stick, world.BlockAccessor.GetBlockEntity<BlockEntityChalkMold>(pos)?.Ink ?? default));
        return [.. Enumerable.Range(0, Slots).Select(_ => new ItemStack(stick))];
    }

    bool TakeSticks(IWorldAccessor world, IPlayer byPlayer, BlockPos pos)
    {
        if (world.Side != EnumAppSide.Server) return true;
        foreach (var stick in Sticks(world, pos))
        {
            byPlayer.InventoryManager.TryGiveItemstack(stick, true);
            if (stick.StackSize > 0) world.SpawnItemEntity(stick, pos.ToVec3d().Add(0.5, 0.2, 0.5));
        }
        if (world.BlockAccessor.GetBlockEntity<BlockEntityChalkMold>(pos) is { } mold) mold.Become("empty");
        else world.BlockAccessor.SetBlock(world.GetBlock(CodeWithVariant("type", "empty"))!.Id, pos);
        return true;
    }
}
