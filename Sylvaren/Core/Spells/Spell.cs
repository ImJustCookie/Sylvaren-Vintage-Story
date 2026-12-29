using Sylvaren.Core.Circles;

namespace Sylvaren.Core.Spells;

public sealed record Spell(string Code, IReadOnlyList<IReadOnlyList<string>> Slots)
{
    public static readonly IReadOnlyList<Spell> All =
    [
        new("kindledspirit", [["eli"], ["fael", "luna"], ["niraen"], ["thal"]]) { OfferingBySlot = new Dictionary<int, string> { [1] = "game:candle" }, Uses = 3 },
    ];

    public IReadOnlyDictionary<int, string> OfferingBySlot { get; init; } = new Dictionary<int, string>();

    public int Uses { get; init; } = 1;

    public static Spell? Of(Circle circle) => Of(circle.Spell);

    public static Spell? Of(string? code) => All.FirstOrDefault(spell => spell.Code == code);

    public static bool WornOut(Circle circle) => Of(circle) is { } spell && circle.Casts >= spell.Uses;

    public IEnumerable<IReadOnlyList<string>> Variants()
    {
        IEnumerable<IReadOnlyList<string>> variants = [[]];
        foreach (var slot in Slots)
            variants = variants.SelectMany(v => slot.Select(code => (IReadOnlyList<string>)[.. v, code]));
        return variants;
    }

    public IReadOnlyList<string> InSpellOrder(IEnumerable<string> runes) => Slots.SelectMany(slot => slot).Where(runes.Contains).Distinct().ToList();

    public bool IsSolvedBy(IReadOnlyList<string> runes) => runes.All(code => Slots.Any(slot => slot.Contains(code))) && Slots.All(slot => slot.Any(runes.Contains));

    public IReadOnlyList<string>? VariantOf(IEnumerable<string> written)
    {
        var sorted = written.Order().ToList();
        return Variants().FirstOrDefault(v => v.Order().SequenceEqual(sorted));
    }
}
