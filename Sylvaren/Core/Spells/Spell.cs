using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;

namespace Sylvaren.Core.Spells;

public sealed record Spell(string Code, IReadOnlyList<IReadOnlyList<string>> Slots)
{
    public static readonly IReadOnlyList<Spell> All =
    [
        new("kindledspirit", [["eli"], ["fael", "luna"], ["niraen"], ["thal"]]) { Offerings = new Dictionary<int, string> { [1] = "game:candle" }, Uses = 3 },
    ];

    // slot -> item code laid on that slot's rune
    public IReadOnlyDictionary<int, string> Offerings { get; init; } = new Dictionary<int, string>();

    public int Uses { get; init; } = 1;

    public static Spell? Of(Circle circle) => All.FirstOrDefault(s => s.Code == circle.Spell);

    public static bool WornOut(Circle circle) => Of(circle) is { } spell && circle.Casts >= spell.Uses;

    public IEnumerable<IReadOnlyList<string>> Variants()
    {
        IEnumerable<IReadOnlyList<string>> variants = [[]];
        foreach (var slot in Slots)
            variants = variants.SelectMany(v => slot.Select(code => (IReadOnlyList<string>)[.. v, code]));
        return variants;
    }

    // the runes of this spell among those, in the spell's own order
    public IReadOnlyList<string> InOrder(IEnumerable<string> runes) => Slots.SelectMany(slot => slot).Where(runes.Contains).Distinct().ToList();

    // still true after an update: nothing foreign, nothing missing
    public bool IsSolvedBy(IReadOnlyList<string> runes) => runes.All(code => Slots.Any(slot => slot.Contains(code))) && Slots.All(slot => slot.Any(runes.Contains));

    public IReadOnlyList<string>? VariantOf(IEnumerable<string> written)
    {
        var sorted = written.Order().ToList();
        return Variants().FirstOrDefault(v => v.Order().SequenceEqual(sorted));
    }
}
