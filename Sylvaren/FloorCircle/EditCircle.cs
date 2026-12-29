using Sylvaren.Chalk;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren.FloorCircle;

public static class EditCircle
{
    public const double Reach = 6;

    public static void Receive(IServerPlayer player, BlockEntityCircle circle, int packet, byte[] data)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (ChalkStick.Ink(slot) is not { Magic: true } ink || player.Entity.Pos.DistanceTo(circle.Pos.ToVec3d().Add(0.5, 0, 0.5)) > Reach || circle.Circle.Casts > 0) return;
        int? chalk = packet switch
        {
            RuneEdit.Packet when Incoming.Read<RuneEdit>(data) is { } edit => Rune(circle.Circle, edit, ink),
            RuneMove.Packet when Incoming.Read<RuneMove>(data) is { } move => Move(circle, move),
            LineEdit.Packet when Incoming.Read<LineEdit>(data) is { } edit => Line(circle.Circle, edit, ink),
            TriggerEdit.Packet when Incoming.Read<TriggerEdit>(data) is { } edit => CycleTrigger(circle.Circle, edit),
            SpellChoice.Packet when Incoming.Read<SpellChoice>(data) is { } choice => Choose(circle, player, choice, ink),
            _ => null,
        };
        if (chalk is not int used) return;
        circle.Offerings.DropWithoutRune();
        if (packet != TriggerEdit.Packet) circle.Circle.Disarm();
        circle.MarkDirty(true);
        if (used > 0 && player.WorldData.CurrentGameMode != EnumGameMode.Creative && slot.Itemstack is { } stick)
            stick.Collectible.DamageItem(player.Entity.World, player.Entity, slot, used);
    }

    static int? Rune(Circle circle, RuneEdit edit, ChalkInk ink)
    {
        if (edit.Place is < 0 or >= Layout.Places || edit.Size is < 1 or > Layout.MaxSize || edit.Turn is < 0 or >= Figure.RingDots) return null;
        var written = new Figure(edit.Strokes, edit.Marks);
        if (!written.IsEmpty && (!written.IsValid || circle.Spell == null || circle.IsMeditation)) return null;
        var laid = written.Turned(edit.Turn);
        bool turned = edit.Turn != circle.TurnAt(edit.Place);
        if (circle.IsAnchored(edit.Place) && (laid != circle.FigureAt(edit.Place) || turned)) return null;
        bool changed = laid != circle.FigureAt(edit.Place) || turned;
        changed |= circle.SetSize(edit.Place, edit.Size);
        int chalk = circle.Write(edit.Place, written, edit.Turn, edit.Traced, ink);
        if (!changed && chalk == 0) return null;
        Bridges.Prune(circle);
        return chalk;
    }

    static int? Move(BlockEntityCircle entity, RuneMove move)
    {
        if (!entity.Circle.MoveOrSwap(move.From, move.To)) return null;
        entity.Offerings.Move(move.From, move.To);
        Bridges.Prune(entity.Circle);
        return 0;
    }

    static int? Line(Circle circle, LineEdit edit, ChalkInk ink)
    {
        if (edit.Remove) return circle.RemoveLine(edit.A, edit.B) ? 0 : null;
        if (circle.Spell == null || circle.IsMeditation) return null;
        if (circle.HasLine(edit.A, edit.B))
        {
            if (circle.LineInk(edit.A, edit.B) == ink) return null;
            circle.RemoveLine(edit.A, edit.B);
            circle.AddLine(edit.A, edit.B, ink);
            return 1;
        }
        return Bridges.CanDraw(circle, edit.A, edit.B) && circle.AddLine(edit.A, edit.B, ink) ? 1 : null;
    }

    static int? Choose(BlockEntityCircle entity, IServerPlayer player, SpellChoice choice, ChalkInk ink)
    {
        var circle = entity.Circle;
        if (choice.Code == null)
        {
            if (circle.Spell == null || !circle.IsFresh || circle.IsMeditation) return null;
            foreach (var anchor in circle.Anchors) circle.SetFigure(anchor.Place, default);
            circle.Choose(null, []);
            return 0;
        }
        var mod = entity.Api.ModLoader.GetModSystem<SylvarenModSystem>();
        if (!circle.IsBlank || circle.Spell != null || mod.World is not { } world || mod.Script is not { } script) return null;
        if (Spell.All.FirstOrDefault(s => s.Code == choice.Code) is not { } spell) return null;
        if (!world.Spells.TryGetValue(choice.Code, out var saved)) return null;
        var at = player.Entity.Pos;
        circle.Choose(choice.Code, saved.Pattern.Given(), Gap.Facing(at.X - entity.Pos.X - 0.5, at.Z - entity.Pos.Z - 0.5), player.PlayerUID);
        foreach (var anchor in circle.Anchors) circle.Write(anchor.Place, script.FigureOf(spell.Slots[anchor.Slot][0]), anchor.Turn, 0, ink);
        return 0;
    }

    static int? CycleTrigger(Circle circle, TriggerEdit edit)
    {
        if (circle.IsMeditation) return null;
        circle.CycleTrigger(edit.Backwards);
        return 0;
    }
}
