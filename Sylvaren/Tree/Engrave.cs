using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Trees;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Util;

namespace Sylvaren.Tree;

// a chisel in the bark of an aethorn: from dot to dot, a tap for a mark, the left button rubs out
public class Engrave(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    static (BlockEntityHeart Heart, BarkFace Face, Drag Drag)? carving;
    static (BlockEntityHeart Heart, BarkFace Face, Figure Left)? rubbing;

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || byEntity.World.BlockAccessor.GetBlock(blockSel.Position) is not BlockAethornWood) return;
        handHandling = EnumHandHandling.PreventDefault;
        handling = EnumHandling.PreventSubsequent;
        if (!firstEvent || byEntity.World.Api is not ICoreClientAPI capi) return;
        carving = null;
        if (rubbing != null || Runes(capi).BarkAt(blockSel) is not var (heart, face)) return;
        if (!CarveRune.HasTools(capi.World.Player)) capi.TriggerIngameError(this, "nohammer", Lang.Get("Requires a hammer in the off hand"));
        else if (!Bonds.MayCarve(capi.World.Player, heart)) capi.TriggerIngameError(this, "taken", Lang.Get("sylvaren:carve-taken"));
        else if (heart.Runes.IsFull && heart.Runes[face].IsEmpty) capi.TriggerIngameError(this, "full", Lang.Get("sylvaren:carve-full"));
        else
        {
            carving = (heart, face, new Drag());
            Follow(capi, blockSel);
        }
    }

    public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling)
    {
        if (carving == null || byEntity.World.Api is not ICoreClientAPI capi) return false;
        handling = EnumHandling.PreventSubsequent;
        Follow(capi, blockSel);
        return true;
    }

    public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) => End(byEntity, true, ref handling);

    // letting go of the button comes here first
    public override bool OnHeldInteractCancel(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
    {
        End(byEntity, cancelReason == EnumItemUseCancelReason.ReleasedMouse, ref handling);
        return true;
    }

    public override void OnHeldAttackStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || byEntity.World.BlockAccessor.GetBlock(blockSel.Position) is not BlockAethornWood || (byEntity as EntityPlayer)?.Player is not { } player || !CarveRune.HasTools(player)) return;
        // a chisel never breaks the bark it carves
        handHandling = EnumHandHandling.PreventDefault;
        handling = EnumHandling.PreventSubsequent;
        if (carving != null || byEntity.World.Api is not ICoreClientAPI capi || Runes(capi).BarkAt(blockSel) is not var (heart, face)) return;
        rubbing = (heart, face, heart.Runes[face]);
        Rub(capi, blockSel);
    }

    public override bool OnHeldAttackStep(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel, ref EnumHandling handling)
    {
        if (rubbing == null || byEntity.World.Api is not ICoreClientAPI capi) return false;
        handling = EnumHandling.PreventSubsequent;
        Rub(capi, blockSelection);
        return true;
    }

    public override void OnHeldAttackStop(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) => EndRub(byEntity, ref handling);

    public override bool OnHeldAttackCancel(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel, EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
    {
        EndRub(byEntity, ref handling);
        return true;
    }

    static void EndRub(EntityAgent byEntity, ref EnumHandling handling)
    {
        if (rubbing is not var (heart, face, left) || byEntity.World.Api is not ICoreClientAPI capi) return;
        handling = EnumHandling.PreventSubsequent;
        rubbing = null;
        Runes(capi).Carving = null;
        Send(capi, heart, face, left);
    }

    static void Rub(ICoreClientAPI capi, BlockSelection? blockSel)
    {
        if (rubbing is not var (heart, face, left) || blockSel == null || Runes(capi).BarkAt(blockSel) != (heart, face)) return;
        var (x, y) = RuneRenderer.OnFace(blockSel);
        var now = RuneCut.RubbedAt(heart.Runes[face], left, x * RuneCut.PixelsToDot, y * RuneCut.PixelsToDot);
        rubbing = (heart, face, now);
        Runes(capi).Carving = (heart, face, now);
        if (now != left) Chip(capi, blockSel, "game:sounds/player/scrape");
    }

    static void Chip(ICoreClientAPI capi, BlockSelection at, string sound)
    {
        capi.World.PlaySoundAt(new AssetLocation(sound), at.Position.X + 0.5, at.Position.Y + 0.5, at.Position.Z + 0.5, null, true, 16, 0.6f);
        capi.World.SpawnCubeParticles(at.Position, at.Position.ToVec3d().Add(at.HitPosition), 0.1f, 4, 0.35f);
    }

    static void End(EntityAgent byEntity, bool isDone, ref EnumHandling handling)
    {
        if (carving is not var (heart, face, drag) || byEntity.World.Api is not ICoreClientAPI capi) return;
        handling = EnumHandling.PreventSubsequent;
        carving = null;
        Runes(capi).Carving = null;
        var before = heart.Runes[face];
        if (isDone) Send(capi, heart, face, drag.Dots.Count == 1 ? before.WithNextMark(drag.Dots[0]) : drag.Onto(before));
    }

    static RuneRenderer Runes(ICoreClientAPI capi) => capi.ModLoader.GetModSystem<RuneRenderer>();

    static void Follow(ICoreClientAPI capi, BlockSelection? blockSel)
    {
        if (carving is not var (heart, face, drag) || blockSel == null || Runes(capi).BarkAt(blockSel) != (heart, face)) return;
        int before = drag.Dots.Count;
        var (x, y) = RuneRenderer.OnFace(blockSel);
        // a screen has up the other way
        if (Layout.DotOnRune(x, -y) is int dot) drag.Over(dot);
        Runes(capi).Carving = (heart, face, drag.Onto(heart.Runes[face]));
        if (drag.Dots.Count > before) Chip(capi, blockSel, "game:sounds/block/wood-tool");
    }

    static void Send(ICoreClientAPI capi, BlockEntityHeart heart, BarkFace face, Figure figure)
    {
        if (figure == heart.Runes[face]) return;
        // shown until the server answers
        heart.Runes.Set(face, figure);
        capi.Network.SendBlockEntityPacket(heart.Pos, CarveRune.Packet, SerializerUtil.Serialize(new CarveRune { X = face.At.X, Y = face.At.Y, Z = face.At.Z, Side = face.Side, Strokes = figure.Strokes, Marks = figure.Marks }));
    }
}
