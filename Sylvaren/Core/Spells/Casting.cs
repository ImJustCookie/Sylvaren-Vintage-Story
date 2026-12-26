using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Spells;

public enum Hint
{
    NoSpell,
    Scribble,
    NotTheSpell,
    Sign,
    OpenMark,
    Apart,
    NoOffering,
}

public sealed record Casting(Spell? Spell, IReadOnlyList<string>? Variant, Hint? Failure, IReadOnlyList<int> Burnt)
{
    public static Casting Read(Circle circle, WorldScript script, IReadOnlyDictionary<int, string> offered)
    {
        if (Spell.All.FirstOrDefault(s => s.Code == circle.Spell) is not { } spell) return Fails(Hint.NoSpell);
        var runes = Enumerable.Range(0, Layout.Places).Where(p => !circle.FigureAt(p).IsEmpty).ToDictionary(p => p, p => script.Read(circle.FigureAt(p)));
        if (runes.Values.Any(r => r == null)) return Fails(Hint.Scribble);
        if (spell.VariantOf(runes.Values.Select(r => r!.Code)) is not { } variant) return Fails(Hint.NotTheSpell);
        foreach (var anchor in circle.Anchors)
            if (anchor.Slot >= spell.Slots.Count || !runes.TryGetValue(anchor.Place, out var rune) || !spell.Slots[anchor.Slot].Contains(rune!.Code)
                || circle.FigureAt(anchor.Place) != script.FigureOf(rune.Code).Turned(anchor.Turn))
                return Fails(Hint.Sign);
        var faults = Bridges.Faults(circle);
        if (faults.Contains(BridgeFault.OpenMark)) return Fails(Hint.OpenMark);
        if (faults.Contains(BridgeFault.Apart)) return Fails(Hint.Apart);
        var burnt = new List<int>();
        foreach (var (slot, item) in spell.Offerings)
        {
            int place = runes.First(r => r.Value!.Code == variant[slot]).Key;
            if (offered.GetValueOrDefault(place) != item) return Fails(Hint.NoOffering);
            burnt.Add(place);
        }
        return new Casting(spell, variant, null, burnt);
    }

    static Casting Fails(Hint hint) => new(null, null, hint, []);
}
