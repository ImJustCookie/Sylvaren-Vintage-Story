using Sylvaren.Core.Circles;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Config;

namespace Sylvaren.Chalk;

public class DrawChalk(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    const int SendEveryMs = 50, KeepTraceMs = 1000;
    const string DrawingKey = "sylvaren:drawing";

    SkillItem[]? modes;

    static ChalkStroke? stroke;
    static (BlockEntityCircle Circle, ClosingStroke Trace)? closing;
    static bool moved;
    static long sentAt;

    // molds used to give their sticks in one stack
    public override void OnDestroyItem(IWorldAccessor world, Entity byEntity, ItemSlot itemSlot, ref EnumHandling bhHandling)
    {
        if (itemSlot.Itemstack is not { StackSize: > 1 } sticks) return;
        bhHandling = EnumHandling.PreventDefault;
        sticks.StackSize--;
        collObj.SetDurability(sticks, collObj.GetMaxDurability(sticks));
        world.PlaySoundAt(HeldSounds.ToolBreak, byEntity);
    }

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent,
        ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || BlockEntityCircle.At(byEntity.World, blockSel.Position) is not { } circle)
        {
            BeginStroke(byEntity, blockSel, false, ref handHandling, ref handling);
            return;
        }
        byEntity.Attributes.SetBool(DrawingKey, false);
        handHandling = EnumHandHandling.PreventDefaultAction;
        handling = EnumHandling.PreventSubsequent;
        if (!firstEvent || byEntity.World.Api is not ICoreClientAPI capi) return;
        if (ChalkStick.Ink(slot) is not { Magic: true })
        {
            capi.TriggerIngameError(this, "plainchalk", Lang.Get("sylvaren:circle-plainchalk"));
            return;
        }
        var (x, z) = circle.GridAt(blockSel);
        if (circle.Circle is { Spell: not null, Armed: false, IsBurnt: false } open && !circle.Kindling && ClosingStroke.StartsAt(open.Gap, x, z))
        {
            closing = (circle, new ClosingStroke(open.Gap));
            TraceClosingStroke(blockSel);
            return;
        }
        if (circle.Circle.IsBurnt) capi.TriggerIngameError(this, "circleused", Lang.Get("sylvaren:circle-used"));
        else new GuiDialogCircle(capi, circle.Pos).TryOpen();
    }

    public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
    {
        if (closing == null || byEntity.World.Side != EnumAppSide.Client) return ContinueIfDrawing(byEntity, blockSel, false, ref handling);
        handling = EnumHandling.PreventSubsequent;
        TraceClosingStroke(blockSel);
        return true;
    }

    public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
    {
        FinishClosingStroke(byEntity);
        EndStroke(byEntity, ref handling);
    }

    public override bool OnHeldInteractCancel(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel,
        EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
    {
        FinishClosingStroke(byEntity);
        EndStroke(byEntity, ref handling);
        return true;
    }

    static void TraceClosingStroke(BlockSelection? blockSel)
    {
        if (closing is not var (circle, trace)) return;
        var (x, z) = blockSel != null && BlockEntityCircle.At(circle.Api.World, blockSel.Position) == circle ? circle.GridAt(blockSel) : (-Layout.Size, -Layout.Size);
        trace.Add(x, z);
        circle.Preview(trace.Broken ? null : (trace.From, trace.To));
    }

    static void FinishClosingStroke(EntityAgent byEntity)
    {
        if (closing is not var (circle, trace) || byEntity.World.Api is not ICoreClientAPI capi) return;
        closing = null;
        if (!trace.Closed)
        {
            circle.Preview(null);
            return;
        }
        capi.Network.SendBlockEntityPacket(circle.Pos, Kindle.Close);
        // it stays until the server answers, a refusal says nothing
        capi.Event.RegisterCallback(_ =>
        {
            if (capi.World.BlockAccessor.GetBlockEntity(circle.Pos) == circle) circle.Preview(null);
        }, KeepTraceMs);
    }

    public override void OnHeldAttackStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel,
        ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || BlockEntityCircle.At(byEntity.World, blockSel.Position) is not { Circle.Armed: true } armed
            || !CirclePainter.IsOnBorder(armed.GridAt(blockSel).X, armed.GridAt(blockSel).Z, Layout.Size))
        {
            BeginStroke(byEntity, blockSel, true, ref handHandling, ref handling);
            return;
        }
        handHandling = EnumHandHandling.PreventDefaultAction;
        handling = EnumHandling.PreventSubsequent;
        if (byEntity.World.Api is not ICoreClientAPI capi) return;
        if (armed.Circle.Author.Length > 0 && armed.Circle.Author != capi.World.Player.PlayerUID)
            capi.TriggerIngameError(this, "circlenotyours", Lang.Get("sylvaren:circle-notyours"));
        else capi.Network.SendBlockEntityPacket(armed.Pos, Kindle.Open);
    }

    public override bool OnHeldAttackStep(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel, ref EnumHandling handling) =>
        ContinueIfDrawing(byEntity, blockSelection, true, ref handling);

    public override void OnHeldAttackStop(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) =>
        EndStroke(byEntity, ref handling);

    public override bool OnHeldAttackCancel(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel,
        EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
    {
        EndStroke(byEntity, ref handling);
        return true;
    }

    static bool Drawing(EntityAgent byEntity) => byEntity.Attributes.GetBool(DrawingKey);

    void BeginStroke(EntityAgent byEntity, BlockSelection? blockSel, bool rubOut, ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        bool onSurface = ChalkPlane.At(byEntity.World, blockSel) is not null;
        byEntity.Attributes.SetBool(DrawingKey, onSurface);
        if (!onSurface) return;
        handHandling = EnumHandHandling.PreventDefaultAction;
        handling = EnumHandling.PreventSubsequent;
        if (byEntity.World.Api is ICoreClientAPI) stroke = null;
        ContinueStroke(byEntity, blockSel, rubOut);
    }

    static bool ContinueIfDrawing(EntityAgent byEntity, BlockSelection? blockSel, bool rubOut, ref EnumHandling handling)
    {
        if (!Drawing(byEntity)) return false;
        handling = EnumHandling.PreventSubsequent;
        return ContinueStroke(byEntity, blockSel, rubOut);
    }

    static void EndStroke(EntityAgent byEntity, ref EnumHandling handling)
    {
        if (!Drawing(byEntity)) return;
        handling = EnumHandling.PreventSubsequent;
        byEntity.Attributes.SetBool(DrawingKey, false);
        if (byEntity.World.Api is not ICoreClientAPI capi || stroke == null) return;
        stroke.Done = true;
        moved = true;
        SendStroke(capi);
        stroke = null;
    }

    static bool ContinueStroke(EntityAgent byEntity, BlockSelection? blockSel, bool rubOut)
    {
        if (byEntity.World.Api is not ICoreClientAPI capi) return true;
        var point = ChalkPlane.At(byEntity.World, blockSel);
        if (stroke != null && (point is not { } p || p.Face != stroke.Face || p.Depth != stroke.Depth))
        {
            SendStroke(capi);
            stroke = null;
        }
        if (point is not { } at) return true;

        if (stroke == null) stroke = new ChalkStroke { Face = at.Face, Depth = at.Depth, RubOut = rubOut, Points = [at.U, at.V] };
        else if (stroke.Points[^2] != at.U || stroke.Points[^1] != at.V)
        {
            stroke.Points.Add(at.U);
            stroke.Points.Add(at.V);
        }
        else return true;

        moved = true;
        int reach = rubOut ? ChalkStick.Eraser(capi.World.Player.InventoryManager.ActiveHotbarSlot) : 0;
        var ink = ChalkStick.Ink(capi.World.Player.InventoryManager.ActiveHotbarSlot) ?? default;
        foreach (var (pos, fromU, fromV, toU, toV) in ChalkPlane.Segments(stroke, stroke.Points.Count - 2, reach))
            if (capi.World.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos) is { } chalk && chalk.Mark(ChalkPlane.Facing(stroke), fromU, fromV, toU, toV, rubOut, reach, ink) > 0)
                capi.World.BlockAccessor.MarkBlockDirty(pos);
        if (capi.ElapsedMilliseconds - sentAt >= SendEveryMs || stroke.Points.Count >= ChalkStroke.MaxPoints) SendStroke(capi);
        return true;
    }

    static void SendStroke(ICoreClientAPI capi)
    {
        if (stroke == null || !moved) return;
        capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(stroke);
        sentAt = capi.ElapsedMilliseconds;
        moved = false;
        stroke = new ChalkStroke { Face = stroke.Face, Depth = stroke.Depth, RubOut = stroke.RubOut, Points = [stroke.Points[^2], stroke.Points[^1]] };
    }

    public static void DrawPendingStrokeOn(BlockEntityChalk chalk)
    {
        if (stroke == null || chalk.Api is not ICoreClientAPI capi) return;
        var slot = capi.World.Player.InventoryManager.ActiveHotbarSlot;
        int reach = stroke.RubOut ? ChalkStick.Eraser(slot) : 0;
        foreach (var (pos, fromU, fromV, toU, toV) in ChalkPlane.Segments(stroke, 0, reach))
            if (pos == chalk.Pos) chalk.Mark(ChalkPlane.Facing(stroke), fromU, fromV, toU, toV, stroke.RubOut, reach, ChalkStick.Ink(slot) ?? default);
    }

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        if (api is ICoreClientAPI capi) modes = [LoadMode(capi, "fine"), LoadMode(capi, "broad"), LoadMode(capi, "huge")];
    }

    public override void OnUnloaded(ICoreAPI api) => (stroke, closing) = (null, null);

    static SkillItem LoadMode(ICoreClientAPI capi, string code)
    {
        var icon = new LoadedTexture(capi);
        capi.Render.GetOrLoadTexture(new AssetLocation("sylvaren", "textures/icons/chalk-" + code + ".png"), ref icon);
        return new SkillItem { Code = new AssetLocation("sylvaren", code), Name = Lang.Get("sylvaren:chalkmode-" + code) }.WithIcon(capi, icon);
    }

    public override SkillItem[] GetToolModes(ItemSlot slot, IClientPlayer forPlayer, BlockSelection blockSel) => modes ?? [];

    public override int GetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection) => slot.Itemstack?.Attributes.GetInt(ChalkStick.ToolModeKey) ?? 0;

    public override void SetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection, int toolMode) =>
        slot.Itemstack?.Attributes.SetInt(ChalkStick.ToolModeKey, toolMode);
}
