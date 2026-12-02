using System.Collections.Generic;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Spells;

public sealed record SpellPicks(int Edition, Dictionary<string, int> Patterns)
{
    // saved picks stay, spells new to the world get one
    public static SpellPicks For(long seed, IReadOnlyList<Edition> editions, SpellPicks? saved)
    {
        int edition = saved?.Edition ?? Index(seed, "edition", editions.Count);
        var patterns = new Dictionary<string, int>(saved?.Patterns ?? []);
        foreach (var spell in Spell.All)
            if (!patterns.ContainsKey(spell.Code) && editions[edition].Patterns.TryGetValue(spell.Code, out var choices))
                patterns[spell.Code] = Index(seed, spell.Code, choices.Count);
        return new SpellPicks(edition, patterns);
    }

    static int Index(long seed, string text, int count) => (int)((uint)WorldScript.Hash(seed, text) % (uint)count);
}
