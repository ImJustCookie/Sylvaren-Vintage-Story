using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Sylvaren.Core.Spells;

public sealed record Edition(Dictionary<string, int> Exits, Dictionary<string, List<SpellPattern>> Patterns)
{
    static readonly JsonSerializerOptions json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static List<Edition> Parse(string text) =>
        [.. (JsonSerializer.Deserialize<Stored[]>(text, json) ?? []).Select(e => new Edition(
            e.Exits,
            e.Patterns.ToDictionary(s => s.Key, s => s.Value.Select(p => new SpellPattern(p.Places, p.Turns, [.. p.Lines.Select(l => (l[0], l[1]))], p.Anchors)).ToList())))];

    public static string Write(IEnumerable<Edition> editions) =>
        JsonSerializer.Serialize(editions.Select(e => new Stored(
            e.Exits,
            e.Patterns.ToDictionary(s => s.Key, s => s.Value.Select(p => new StoredPattern(p.Places, p.Turns, [.. p.Lines.Select(l => new[] { l.A, l.B })], p.Anchors)).ToArray()))), json);

    sealed record Stored(Dictionary<string, int> Exits, Dictionary<string, StoredPattern[]> Patterns);

    sealed record StoredPattern(int[] Places, int[] Turns, int[][] Lines, int[] Anchors);
}
