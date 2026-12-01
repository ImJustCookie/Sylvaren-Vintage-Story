using System;
using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Circles;

public enum Difficulty
{
    Impossible,
    Easy,
    Medium,
    Hard,
    VeryHard,
}

public sealed record PuzzleRune(Figure Figure, int? Anchor);

public sealed record Reading(Difficulty Difficulty, int Score, int Steps, int Guesses, int DeadEnds, int[]? Places, List<(int A, int B)>? Lines);

public static class Puzzle
{
    const int Easy = 10, Medium = 19, Hard = 45, GiveUp = 200;

    public static Reading Solve(IReadOnlyList<PuzzleRune> runes) => new Solver(runes).Run();

    public static Difficulty Rate(int score) => score <= Easy ? Difficulty.Easy : score <= Medium ? Difficulty.Medium : score <= Hard ? Difficulty.Hard : Difficulty.VeryHard;

    public static int[]? SmallestSizes(int[] board, IReadOnlyList<(int A, int B)> lines)
    {
        var sizes = new int[Layout.Places];
        for (int p = 0; p < Layout.Places; p++)
        {
            if (board[p] < 0) continue;
            int need = Math.Max(1, lines.Where(l => l.A == p || l.B == p).Select(l => ReachNeeded(l.A, l.B)).DefaultIfEmpty(1).Max());
            int allowed = 0;
            for (int s = 1; s <= Layout.MaxSize; s++)
                if (lines.All(l => l.A == p || l.B == p || Bridges.Clearance(p, l.A, l.B) >= Layout.LetterRadius(s))) allowed = s;
            if (need > allowed) return null;
            sizes[p] = need;
        }
        return sizes;
    }

    static int ReachNeeded(int a, int b)
    {
        double length = Geometry.Distance(Layout.PlaceCentre(a), Layout.PlaceCentre(b));
        return length <= Bridges.Reach[1] ? 1 : length <= Bridges.Reach[2] ? 2 : 3;
    }

    sealed class State
    {
        public int[] Board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        public List<int> Loose = [];
        public List<(int A, int B)> Lines = [];
        public HashSet<(int Place, int Mark)> Used = [];

        public State Copy() => new() { Board = [.. Board], Loose = [.. Loose], Lines = [.. Lines], Used = [.. Used] };
    }

    readonly record struct Option(int Line, int Place, int Kind);

    sealed class Solver(IReadOnlyList<PuzzleRune> runes)
    {
        readonly int[] kinds = runes.Select(r => Exits(r.Figure)).ToArray();
        int steps, guesses, dead;
        double branch;

        static int Exits(Figure figure) => Enumerable.Range(0, Figure.RingDots).Sum(dot => Bridges.IsExit(figure, dot) ? 1 << dot : 0);

        bool Facing(int rune, int from, int to) => (kinds[rune] >> Bridges.MarkTowards(from, to) & 1) == 1;

        int RuneOfKind(int kind) => Array.IndexOf(kinds, kind);

        static IEnumerable<int> Placed(State st) => Enumerable.Range(0, Layout.Places).Where(p => st.Board[p] >= 0);

        List<int> LooseKinds(State st) => st.Loose.Select(i => kinds[i]).Distinct().ToList();

        static bool Free(State st, int place, int mark) => !st.Used.Contains((place, mark));

        static bool Clear(State st, int a, int b) =>
            !Placed(st).Any(k => k != a && k != b && Bridges.Clearance(k, a, b) < Layout.LetterRadius(1)) && !st.Lines.Any(l => Bridges.Cross((a, b), l));

        List<Option> Options(State st, int p, int mark)
        {
            var options = new List<Option>();
            for (int q = 0; q < Layout.Places; q++)
            {
                if (q == p || Bridges.MarkTowards(p, q) != mark || !Clear(st, p, q)) continue;
                if (st.Board[q] >= 0)
                {
                    if (Facing(st.Board[q], q, p) && Free(st, q, Bridges.MarkTowards(q, p))) options.Add(new Option(q, -1, 0));
                }
                else foreach (int kind in LooseKinds(st))
                    if (Facing(RuneOfKind(kind), q, p)) options.Add(new Option(-1, q, kind));
            }
            return options;
        }

        void Apply(State st, Option o, int p)
        {
            if (o.Line >= 0)
            {
                st.Lines.Add((p, o.Line));
                st.Used.Add((p, Bridges.MarkTowards(p, o.Line)));
                st.Used.Add((o.Line, Bridges.MarkTowards(o.Line, p)));
                return;
            }
            int rune = st.Loose.First(i => kinds[i] == o.Kind);
            st.Loose.Remove(rune);
            st.Board[o.Place] = rune;
        }

        bool Propagate(State st)
        {
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (int p in Placed(st).ToList())
                    for (int mark = 0; mark < Figure.RingDots; mark++)
                    {
                        if ((kinds[st.Board[p]] >> mark & 1) == 0 || !Free(st, p, mark)) continue;
                        var options = Options(st, p, mark);
                        if (options.Count == 0) return false;
                        if (options.Count == 1) { Apply(st, options[0], p); steps++; moved = true; }
                    }
                foreach (int kind in LooseKinds(st))
                {
                    int count = st.Loose.Count(i => kinds[i] == kind);
                    var spots = Enumerable.Range(0, Layout.Places).Where(q => st.Board[q] < 0 && Enumerable.Range(0, Figure.RingDots).All(mark =>
                        (kind >> mark & 1) == 0 || Enumerable.Range(0, Layout.Places).Any(t => t != q && Bridges.MarkTowards(q, t) == mark
                            && (st.Board[t] >= 0 ? Facing(st.Board[t], t, q) && Free(st, t, Bridges.MarkTowards(t, q)) : LooseKinds(st).Any(x => Facing(RuneOfKind(x), t, q)))))).ToList();
                    if (spots.Count < count) return false;
                    if (spots.Count == count)
                    {
                        foreach (int q in spots) Apply(st, new Option(-1, q, kind), -1);
                        steps += count;
                        moved = true;
                    }
                }
            }
            return true;
        }

        bool Solved(State st)
        {
            if (st.Loose.Count > 0) return false;
            var placed = Placed(st).ToList();
            if (placed.Any(p => Enumerable.Range(0, Figure.RingDots).Any(mark => (kinds[st.Board[p]] >> mark & 1) == 1 && Free(st, p, mark)))) return false;
            var reached = new HashSet<int> { placed[0] };
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (var (a, b) in st.Lines)
                {
                    if (reached.Contains(a) && reached.Add(b)) grew = true;
                    if (reached.Contains(b) && reached.Add(a)) grew = true;
                }
            }
            return placed.All(reached.Contains) && SmallestSizes(st.Board, st.Lines) != null;
        }

        State? Search(State st)
        {
            if (dead > GiveUp) return null;
            if (!Propagate(st)) { dead++; return null; }
            if (Solved(st)) return st;
            (int Place, List<Option> Options)? best = null;
            foreach (int p in Placed(st))
                for (int mark = 0; mark < Figure.RingDots; mark++)
                {
                    if ((kinds[st.Board[p]] >> mark & 1) == 0 || !Free(st, p, mark)) continue;
                    var options = Options(st, p, mark);
                    if (best == null || options.Count < best.Value.Options.Count) best = (p, options);
                }
            if (best is not var (place, choices)) { dead++; return null; }
            guesses++;
            branch += Math.Log2(choices.Count);
            foreach (var o in choices)
            {
                var next = st.Copy();
                Apply(next, o, place);
                if (Search(next) is { } found) return found;
            }
            dead++;
            return null;
        }

        public Reading Run()
        {
            var start = new State();
            for (int i = 0; i < runes.Count; i++)
                if (runes[i].Anchor is int place) start.Board[place] = i;
                else start.Loose.Add(i);
            var found = Search(start);
            int score = (int)Math.Floor(steps + 3 * branch + 6 * dead + 0.5);
            if (found == null) return new Reading(Difficulty.Impossible, score, steps, guesses, dead, null, null);
            var places = new int[runes.Count];
            for (int p = 0; p < Layout.Places; p++) if (found.Board[p] >= 0) places[found.Board[p]] = p;
            return new Reading(Rate(score), score, steps, guesses, dead, places, found.Lines);
        }
    }
}
