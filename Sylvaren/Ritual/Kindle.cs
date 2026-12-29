using Sylvaren.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.Ritual;

// closing the gap kindles the circle: it casts, arms, or fizzles out
public static class Kindle
{
    public const int Close = 5, Open = 6;
    public const int Millis = 2000;

    public static void Receive(IServerPlayer player, BlockEntityCircle entity, int packet)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        var circle = entity.Circle;
        if (ChalkStick.Ink(slot) is not { Magic: true } ink || player.Entity.Pos.DistanceTo(entity.Pos.ToVec3d().Add(0.5, 0, 0.5)) > EditCircle.Reach) return;
        if (packet == Open)
        {
            if (!circle.Armed || (circle.Author.Length > 0 && circle.Author != player.PlayerUID)) return;
            circle.Disarm();
            entity.MarkDirty(true);
            return;
        }
        if (circle.Spell == null || circle.IsMeditation || Spell.WornOut(circle) || circle.Armed || entity.Kindling) return;
        if (Tree.Bonds.BondOf(player.Entity) == null)
        {
            player.SendIngameError("bond", Lang.GetL(player.LanguageCode, "sylvaren:kindle-nobond"));
            return;
        }
        circle.SeamInk = ink;
        entity.Kindling = true;
        entity.MarkDirty(true);
        if (player.WorldData.CurrentGameMode != EnumGameMode.Creative && slot.Itemstack is { } stick) stick.Collectible.DamageItem(player.Entity.World, player.Entity, slot, 1);
        entity.Api.Event.RegisterCallback(_ => Finish(player, entity), Millis);
    }

    static void Finish(IServerPlayer player, BlockEntityCircle entity)
    {
        if (entity.Api.World.BlockAccessor.GetBlockEntity(entity.Pos) != entity) return;
        entity.Kindling = false;
        entity.MarkDirty(true);
        if (player.ConnectionState == EnumClientState.Playing) Cast(player, entity);
    }

    static void Cast(IServerPlayer player, BlockEntityCircle entity)
    {
        var api = entity.Api;
        if (api.ModLoader.GetModSystem<SylvarenModSystem>().Script is not { } script) return;
        var circle = entity.Circle;
        var casting = Casting.Read(circle, script, entity.Offerings.Codes);
        if (casting.Failure is { } hint)
        {
            player.SendMessage(GlobalConstants.CurrentChatGroup, Lang.GetL(player.LanguageCode, "sylvaren:hint-" + hint.ToString().ToLowerInvariant()), EnumChatType.Notification);
            return;
        }
        entity.Offerings.Burn(casting.Burnt);
        Book.SpellBook.Solve(player, casting.Spell!, casting.Variant!, script);
        if (circle.Trigger == Trigger.Now)
        {
            Release.Cast(api, entity, player);
            return;
        }
        circle.Arm();
        entity.MarkDirty(true);
    }
}
