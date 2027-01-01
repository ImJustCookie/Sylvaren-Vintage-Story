using Sylvaren.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public static class Kindle
{
    public const int Close = 5, Open = 6;
    public const int Millis = 7000;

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
        if (circle.Spell == null || circle.IsBurnt || circle.Armed || entity.Kindling) return;
        if (Tree.Bonds.BondOf(player.Entity) == null)
        {
            player.SendIngameError("bond", Lang.GetL(player.LanguageCode, "sylvaren:kindle-nobond"));
            return;
        }
        if (Spell.Of(circle) is { IsRitual: true } && circle.Author.Length > 0 && circle.Author != player.PlayerUID)
        {
            player.SendIngameError("circlenotyours", Lang.GetL(player.LanguageCode, "sylvaren:circle-notyours"));
            return;
        }
        circle.SeamInk = ink;
        var bonds = entity.Api.ModLoader.GetModSystem<Tree.Bonds>();
        var refusal = Read(entity) is not { } casting ? Hint.NoSpell : casting.Failure ?? (bonds.CanPay(Payer(circle, player), casting.Spell!.Price) ? null : Hint.NoMagic);
        entity.Ignite(bonds.ColourOf(Payer(circle, player)), refusal != null);
        player.WearHeldTool(1);
        entity.Api.Event.RegisterCallback(_ => Finish(player, entity, refusal), (int)(Millis * Ember.Lasts(refusal != null)));
    }

    static string Payer(Circle circle, IServerPlayer player) => circle.Author.Length > 0 ? circle.Author : player.PlayerUID;

    static Casting? Read(BlockEntityCircle entity) =>
        entity.Api.ModLoader.GetModSystem<SylvarenModSystem>().Script is { } script ? Casting.Read(entity.Circle, script, entity.Offerings.Codes) : null;

    static void Finish(IServerPlayer player, BlockEntityCircle entity, Hint? refusal)
    {
        if (entity.Api.World.BlockAccessor.GetBlockEntity(entity.Pos) != entity) return;
        entity.PutOut();
        if (player.ConnectionState == EnumClientState.Playing) Cast(player, entity, refusal);
    }

    static void Cast(IServerPlayer player, BlockEntityCircle entity, Hint? refusal)
    {
        var api = entity.Api;
        if (api.ModLoader.GetModSystem<SylvarenModSystem>().Script is not { } script) return;
        var circle = entity.Circle;
        var casting = Casting.Read(circle, script, entity.Offerings.Codes);
        refusal ??= casting.Failure;
        if (refusal == null && !api.ModLoader.GetModSystem<Tree.Bonds>().Pay(Payer(circle, player), casting.Spell!.Price)) refusal = Hint.NoMagic;
        if (refusal is { } hint)
        {
            player.SendMessage(GlobalConstants.CurrentChatGroup, Lang.GetL(player.LanguageCode, "sylvaren:hint-" + hint.ToString().ToLowerInvariant()), EnumChatType.Notification);
            return;
        }
        entity.Offerings.Burn(casting.Burnt);
        Book.SpellBook.Solve(player, casting.Spell!, casting.Variant!, script);
        if (circle.Trigger == Trigger.Now || casting.Spell!.IsRitual)
        {
            Release.Cast(api, entity, player);
            return;
        }
        circle.Arm();
        entity.MarkDirty(true);
    }
}
