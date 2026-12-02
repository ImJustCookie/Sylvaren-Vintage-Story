using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Spells;

public sealed record Spell(string Code, IReadOnlyList<IReadOnlyList<string>> Slots)
{
    public static readonly IReadOnlyList<Spell> All =
    [
        new("lightwisp", [["eli"], ["lumin", "fael", "luna"], ["orin"], ["niraen"]]) { Offerings = new Dictionary<int, string> { [1] = "game:candle" } },
    ];

    // slot -> item code laid on that slot's rune
    public IReadOnlyDictionary<int, string> Offerings { get; init; } = new Dictionary<int, string>();

    public IEnumerable<IReadOnlyList<string>> Variants()
    {
        IEnumerable<IReadOnlyList<string>> variants = [[]];
        foreach (var slot in Slots)
            variants = variants.SelectMany(v => slot.Select(code => (IReadOnlyList<string>)[.. v, code]));
        return variants;
    }

    public IReadOnlyList<string>? VariantOf(IEnumerable<string> written)
    {
        var sorted = written.Order().ToList();
        return Variants().FirstOrDefault(v => v.Order().SequenceEqual(sorted));
    }
}
