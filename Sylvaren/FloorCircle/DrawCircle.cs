using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public class DrawCircle(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    const double Reach = 6;

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent,
        ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || byEntity is not EntityPlayer { Player: { } player }) return;
        var world = byEntity.World;
        if (CircleAt(world, blockSel.Position) is not null)
        {
            handHandling = EnumHandHandling.PreventDefaultAction;
            handling = EnumHandling.PreventSubsequent;
            return;
        }

        if (!firstEvent || !byEntity.Controls.ShiftKey || blockSel.Face != BlockFacing.UP || !world.BlockAccessor.GetBlock(blockSel.Position).SideSolid[BlockFacing.UP.Index]) return;
        handHandling = EnumHandHandling.PreventDefaultAction;
        handling = EnumHandling.PreventSubsequent;
        if (player is IServerPlayer serverPlayer) Place(world, serverPlayer, slot, blockSel.Position.UpCopy());
    }

    public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) => false;

    public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
    {
        if (blockSel != null && CircleAt(byEntity.World, blockSel.Position) is { } drawn) Sketch(drawn, blockSel, slot, byEntity, true);
    }

    public override void OnHeldAttackStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel,
        ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || CircleAt(byEntity.World, blockSel.Position) is null) return;
        handHandling = EnumHandHandling.PreventDefaultAction;
        handling = EnumHandling.PreventSubsequent;
    }

    public override bool OnHeldAttackStep(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel, ref EnumHandling handling) => false;

    public override void OnHeldAttackStop(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
    {
        if (blockSel != null && CircleAt(byEntity.World, blockSel.Position) is { } drawn) Sketch(drawn, blockSel, slot, byEntity, false);
    }

    static void Place(IWorldAccessor world, IServerPlayer player, ItemSlot slot, BlockPos centre)
    {
        if (!OnFlatGround(world, centre))
        {
            player.SendIngameError("uneven", Lang.GetL(player.LanguageCode, "sylvaren:circle-uneven"));
            return;
        }
        if (world.GetBlock(new AssetLocation("sylvaren", "circle")) is not { } circle) return;
        string failure = "";
        var at = new BlockSelection { Position = centre, Face = BlockFacing.UP, HitPosition = new Vec3d(0.5, 0, 0.5) };
        if (!circle.TryPlaceBlock(world, player, slot.Itemstack, at, ref failure))
            player.SendIngameError(failure, Lang.GetL(player.LanguageCode, "placefailure-" + failure));
    }

    void Sketch(BlockEntityCircle circle, BlockSelection at, ItemSlot slot, EntityAgent byEntity, bool paint)
    {
        if (byEntity.World.Side != EnumAppSide.Server || byEntity.Pos.DistanceTo(circle.Pos.ToVec3d().Add(0.5, 0, 0.5)) > Reach) return;
        if (circle.Sketch(at.Position.X + at.HitPosition.X, at.Position.Z + at.HitPosition.Z, paint) && paint) collObj.DamageItem(byEntity.World, byEntity, slot);
    }

    // a circle's middle block is never more than one block from any of its parts
    static BlockEntityCircle? CircleAt(IWorldAccessor world, BlockPos clicked)
    {
        string path = world.BlockAccessor.GetBlock(clicked).Code?.Path ?? "";
        if (path != "circle" && !path.StartsWith("multiblock-")) return null;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (world.BlockAccessor.GetBlockEntity<BlockEntityCircle>(clicked.AddCopy(dx, 0, dz)) is { } circle) return circle;
        return null;
    }

    static bool OnFlatGround(IWorldAccessor world, BlockPos centre)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
                if (!world.BlockAccessor.GetBlock(centre.AddCopy(dx, -1, dz)).SideSolid[BlockFacing.UP.Index]) return false;
        return true;
    }
}
