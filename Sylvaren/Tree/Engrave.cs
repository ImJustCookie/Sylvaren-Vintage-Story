using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Util;

namespace Sylvaren.Tree;

// a chisel in the bark of an aethorn: from dot to dot, a tap for a mark, sneaking planes it all off
public class Engrave(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    static (BlockEntityHeart Heart, int Place, Drag Drag)? carving;

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        if (blockSel == null || byEntity.World.BlockAccessor.GetBlock(blockSel.Position) is not BlockAethornWood) return;
        handHandling = EnumHandHandling.PreventDefault;
        handling = EnumHandling.PreventSubsequent;
        if (!firstEvent || byEntity.World.Api is not ICoreClientAPI capi) return;
        carving = null;
        if (Runes(capi).PlaceAt(blockSel) is not var (heart, place, _, _)) return;
        if (!CarveRune.HasTools(capi.World.Player)) capi.TriggerIngameError(this, "nohammer", Lang.Get("Requires a hammer in the off hand"));
        else if (byEntity.Controls.ShiftKey) Send(capi, heart, place, default);
        else
        {
            carving = (heart, place, new Drag());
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

    static void End(EntityAgent byEntity, bool isDone, ref EnumHandling handling)
    {
        if (carving is not var (heart, place, drag) || byEntity.World.Api is not ICoreClientAPI capi) return;
        handling = EnumHandling.PreventSubsequent;
        carving = null;
        Runes(capi).Carving = null;
        var before = heart.Runes[place];
        if (isDone) Send(capi, heart, place, drag.Dots.Count == 1 ? before.WithNextMark(drag.Dots[0]) : drag.Onto(before));
    }

    static RuneRenderer Runes(ICoreClientAPI capi) => capi.ModLoader.GetModSystem<RuneRenderer>();

    static void Follow(ICoreClientAPI capi, BlockSelection? blockSel)
    {
        if (carving is not var (heart, place, drag) || Runes(capi).PlaceAt(blockSel) is not { } at || at.Heart != heart || at.Place != place) return;
        int before = drag.Dots.Count;
        // a screen has up the other way
        if (Layout.DotOnRune(at.X, -at.Y) is int dot) drag.Over(dot);
        Runes(capi).Carving = (heart, place, drag.Onto(heart.Runes[place]));
        if (drag.Dots.Count <= before) return;
        capi.World.PlaySoundAt(new AssetLocation("game:sounds/block/wood-tool"), blockSel!.Position.X + 0.5, blockSel.Position.Y + 0.5, blockSel.Position.Z + 0.5, null, true, 16, 0.6f);
        capi.World.SpawnCubeParticles(blockSel.Position, blockSel.Position.ToVec3d().Add(blockSel.HitPosition), 0.1f, 4, 0.35f);
    }

    static void Send(ICoreClientAPI capi, BlockEntityHeart heart, int place, Figure figure)
    {
        if (figure == heart.Runes[place]) return;
        // shown until the server answers
        heart.Runes.Show(place, figure);
        capi.Network.SendBlockEntityPacket(heart.Pos, CarveRune.Packet, SerializerUtil.Serialize(new CarveRune { Place = place, Strokes = figure.Strokes, Marks = figure.Marks }));
    }
}
