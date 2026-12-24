using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cake.Core.Diagnostics;
using Cake.Frosting;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace CakeBuild;

[TaskName("Editions")]
public sealed class EditionsTask : FrostingTask<BuildContext>
{
    public const string File = "../Sylvaren/assets/sylvaren/config/editions.json";
    const int Editions = 12, Patterns = 16, MinPatterns = 4, Tries = 20000, MaxAnchors = 2;
    const double ExtraLine = 0.3;

    public override void Run(BuildContext context)
    {
        var editions = System.IO.File.Exists(File) ? Edition.Parse(System.IO.File.ReadAllText(File)) : [];
        for (int e = 0; e < Editions; e++)
        {
            if (e == editions.Count) editions.Add(new Edition([], []));
            var random = new Random(e * 7919 + editions[e].Patterns.Count);
            foreach (var spell in Spell.All.Where(s => !editions[e].Patterns.ContainsKey(s.Code)))
            {
                var found = Fill(editions[e], spell, random);
                if (found < MinPatterns) throw new InvalidOperationException($"edition {e}: {spell.Code} has only {found} patterns");
                context.Log.Information($"edition {e}: {spell.Code}, {found} patterns");
            }
        }
        Directory.CreateDirectory(Path.GetDirectoryName(File)!);
        System.IO.File.WriteAllText(File, Edition.Write(editions) + "\n");
    }

    static int Fill(Edition edition, Spell spell, Random random)
    {
        int slots = spell.Slots.Count;
        var known = spell.Slots.Select(slot => slot.Where(edition.Exits.ContainsKey).Select(code => edition.Exits[code]).Distinct().ToList()).ToList();
        if (known.Any(k => k.Count > 1)) throw new InvalidOperationException($"{spell.Code}: a choice mixes runes with different marks");
        var exits = known.Select(k => k.Count == 1 ? k[0] : (int?)null).ToArray();
        var patterns = new List<SpellPattern>();
        var seen = new HashSet<string>();
        for (int t = 0; t < Tries && patterns.Count < Patterns; t++)
        {
            var places = Enumerable.Range(0, Layout.Places).OrderBy(_ => random.Next()).Take(slots).ToArray();
            if (Lines(places, random) is not { } lines) continue;
            var used = new int[slots];
            foreach (var (a, b) in lines)
            {
                used[a] |= 1 << Bridges.MarkTowards(places[a], places[b]);
                used[b] |= 1 << Bridges.MarkTowards(places[b], places[a]);
            }
            var turns = new int[slots];
            if (Enumerable.Range(0, slots).Any(i => (turns[i] = TurnTo(exits[i] ?? used[i], used[i])) < 0)) continue;
            var dict = spell.Slots.SelectMany((slot, i) => slot.Select(code => (code, exits: exits[i] ?? used[i]))).ToDictionary(x => x.code, x => x.exits);
            (int, int)[] onPlaces = [.. lines.Select(l => (places[l.A], places[l.B]))];
            int wanted = random.Next(10) switch { < 7 => 0, < 9 => 1, _ => 2 };
            foreach (var anchors in Enumerable.Range(0, MaxAnchors + 1).OrderBy(n => n == wanted ? -1 : n).SelectMany(n => Subsets(slots, n).OrderBy(_ => random.Next()))
                .Where(set => set.All(slot => spell.Slots[slot].Count == 1)))
            {
                var pattern = new SpellPattern(places, turns, onPlaces, anchors);
                if (pattern.Check(spell, dict) != null || !seen.Add(string.Join("|", places) + string.Join(",", onPlaces) + string.Join(",", anchors))) continue;
                patterns.Add(pattern);
                for (int i = 0; i < slots; i++) exits[i] ??= used[i];
                break;
            }
        }
        foreach (var (slot, i) in spell.Slots.Select((slot, i) => (slot, i)))
            foreach (var code in slot) if (exits[i] is int e) edition.Exits.TryAdd(code, e);
        if (patterns.Count > 0) edition.Patterns[spell.Code] = patterns;
        return patterns.Count;
    }

    // random tree, then a few extra lines
    static List<(int A, int B)>? Lines(int[] places, Random random)
    {
        int n = places.Length;
        var pairs = (from a in Enumerable.Range(0, n) from b in Enumerable.Range(0, n) where a < b select (A: a, B: b))
            .Where(l => !places.Any(k => k != places[l.A] && k != places[l.B] && Bridges.Clearance(k, places[l.A], places[l.B]) < Layout.LetterRadius(1)))
            .OrderBy(_ => random.Next()).ToList();
        var lines = new List<(int A, int B)>();
        var marks = new HashSet<(int, int)>();
        var group = Enumerable.Range(0, n).ToArray();
        int Root(int x) => group[x] == x ? x : group[x] = Root(group[x]);
        bool Fits((int A, int B) l) =>
            !marks.Contains((l.A, Bridges.MarkTowards(places[l.A], places[l.B]))) && !marks.Contains((l.B, Bridges.MarkTowards(places[l.B], places[l.A])))
            && !lines.Any(m => Bridges.Cross((places[l.A], places[l.B]), (places[m.A], places[m.B])));
        void Add((int A, int B) l)
        {
            lines.Add(l);
            marks.Add((l.A, Bridges.MarkTowards(places[l.A], places[l.B])));
            marks.Add((l.B, Bridges.MarkTowards(places[l.B], places[l.A])));
            group[Root(l.A)] = Root(l.B);
        }
        foreach (var l in pairs) if (Root(l.A) != Root(l.B) && Fits(l)) Add(l);
        if (Enumerable.Range(0, n).Any(i => Root(i) != Root(0))) return null;
        foreach (var l in pairs) if (!lines.Contains(l) && random.NextDouble() < ExtraLine && Fits(l)) Add(l);
        var board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        for (int i = 0; i < n; i++) board[places[i]] = i;
        return Puzzle.SmallestSizes(board, [.. lines.Select(l => (places[l.A], places[l.B]))]) == null ? null : lines;
    }

    static int TurnTo(int exits, int wanted)
    {
        for (int t = 0; t < Figure.RingDots; t++)
            if ((((exits << t) | (exits >> (Figure.RingDots - t))) & 63) == wanted) return t;
        return -1;
    }

    static IEnumerable<int[]> Subsets(int n, int k, int from = 0) =>
        k == 0 ? [[]] : Enumerable.Range(from, n - from).SelectMany(i => Subsets(n, k - 1, i + 1).Select(rest => (int[])[i, .. rest]));
}
