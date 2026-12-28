using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Spells;

public sealed record SavedSpell(string[][] Runes, SpellPattern Pattern);

// Names: the players' true names, by uid
public sealed record WorldSave(int Edition, Dictionary<string, Figure> Figures, Dictionary<string, SavedSpell> Spells, Dictionary<string, Figure>? Names = null)
{
    static readonly JsonSerializerOptions json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };

    public static WorldSave For(long seed, IReadOnlyList<Edition> editions, WorldSave? saved)
    {
        int edition = saved?.Edition ?? Index(seed, "edition", editions.Count);
        var script = new WorldScript(seed, editions[edition].Exits, saved?.Figures, saved?.Names?.Values);
        var spells = new Dictionary<string, SavedSpell>();
        foreach (var spell in Spell.All)
        {
            string[][] runes = [.. spell.Slots.Select(slot => slot.ToArray())];
            if (saved != null && saved.Spells.TryGetValue(spell.Code, out var kept) && Same(kept.Runes, runes)) spells[spell.Code] = kept;
            else if (editions[edition].Patterns.TryGetValue(spell.Code, out var choices)) spells[spell.Code] = new(runes, choices[Index(seed, spell.Code, choices.Count)]);
        }
        return new WorldSave(edition, Rune.All.ToDictionary(rune => rune.Code, rune => script.FigureOf(rune.Code)), spells, saved?.Names ?? []);
    }

    public static WorldSave? Read(byte[] bytes) => JsonSerializer.Deserialize<WorldSave>(bytes, json);

    public byte[] Write() => JsonSerializer.SerializeToUtf8Bytes(this, json);

    static bool Same(string[][] a, string[][] b) => a.Length == b.Length && a.Zip(b).All(slots => slots.First.SequenceEqual(slots.Second));

    static int Index(long seed, string text, int count) => (int)((uint)WorldScript.Hash(seed, text) % (uint)count);
}
