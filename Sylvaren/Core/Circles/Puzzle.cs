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

public sealed record Reading(Difficulty Difficulty, int Score, int Steps, int Guesses, int DeadEnds, int[]? Places, int[]? Turns, List<(int A, int B)>? Lines);

public static class Puzzle
{
    const int Easy = 10, Medium = 19, Hard = 45, GiveUp = 200;

    public static Reading Solve(IReadOnlyList<PuzzleRune> runes) => new Solver(runes, 0).Run();

    public static int Count(IReadOnlyList<PuzzleRune> runes, int cap)
    {
        var solver = new Solver(runes, cap);
        solver.Run();
        return solver.Found;
    }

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

    static int Exits(Figure figure) => Enumerable.Range(0, Figure.RingDots).Sum(dot => Bridges.IsExit(figure, dot) ? 1 << dot : 0);

    static int Turn(int exits, int turns) => ((exits << turns) | (exits >> (Figure.RingDots - turns))) & 63;

    static List<int> Turnings(int exits) => [.. Enumerable.Range(0, Figure.RingDots).Select(t => Turn(exits, t)).Distinct()];

    sealed class State
    {
        public int[] Board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        public int[] Exits = new int[Layout.Places];
        public int[] Used = new int[Layout.Places];
        public List<int> Loose = [];
        public List<(int A, int B)> Lines = [];

        public State Copy() => new() { Board = [.. Board], Exits = [.. Exits], Used = [.. Used], Loose = [.. Loose], Lines = [.. Lines] };
    }

    readonly record struct Option(int Line, int Place, int Rune, int Exits);

    sealed class Solver(IReadOnlyList<PuzzleRune> runes, int cap)
    {
        readonly int[] exits = runes.Select(r => Exits(r.Figure)).ToArray();
        readonly int[] shape = runes.Select(r => Turnings(Exits(r.Figure)).Min()).ToArray();
        int steps, guesses, dead;
        double branch;

        public int Found { get; private set; }

        bool Counting => cap > 0;

        static IEnumerable<int> Placed(State st) => Enumerable.Range(0, Layout.Places).Where(p => st.Board[p] >= 0);

        static bool Free(State st, int place, int mark) => (st.Used[place] >> mark & 1) == 0;

        static bool Facing(State st, int place, int towards)
        {
            int mark = Bridges.MarkTowards(place, towards);
            return (st.Exits[place] >> mark & 1) == 1 && Free(st, place, mark);
        }

        static bool Clear(State st, int a, int b) =>
            !Placed(st).Any(k => k != a && k != b && Bridges.Clearance(k, a, b) < Layout.LetterRadius(1))
            && !st.Lines.Any(l => Bridges.Cross((a, b), l) || l == (a, b) || l == (b, a));

        IEnumerable<int> LooseShapes(State st) => st.Loose.GroupBy(i => shape[i]).Select(g => g.First());

        bool CanFace(State st, int place, int towards) => LooseShapes(st).Any(r => Turnings(exits[r]).Any(e => (e >> Bridges.MarkTowards(place, towards) & 1) == 1));

        List<Option> Options(State st, int p, int mark)
        {
            var options = new List<Option>();
            for (int q = 0; q < Layout.Places; q++)
            {
                if (q == p || Bridges.MarkTowards(p, q) != mark || !Clear(st, p, q)) continue;
                if (st.Board[q] >= 0)
                {
                    if (Facing(st, q, p)) options.Add(new Option(q, -1, -1, 0));
                }
                else foreach (int r in LooseShapes(st))
                    foreach (int e in Turnings(exits[r]))
                        if ((e >> Bridges.MarkTowards(q, p) & 1) == 1) options.Add(new Option(-1, q, r, e));
            }
            return options;
        }

        static void Apply(State st, Option o, int p)
        {
            if (o.Line >= 0)
            {
                st.Lines.Add((p, o.Line));
                st.Used[p] |= 1 << Bridges.MarkTowards(p, o.Line);
                st.Used[o.Line] |= 1 << Bridges.MarkTowards(o.Line, p);
                return;
            }
            st.Loose.Remove(o.Rune);
            st.Board[o.Place] = o.Rune;
            st.Exits[o.Place] = o.Exits;
        }

        IEnumerable<int> OpenMarks(State st, int p) => Enumerable.Range(0, Figure.RingDots).Where(mark => (st.Exits[p] >> mark & 1) == 1 && Free(st, p, mark));

        bool Propagate(State st)
        {
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (int p in Placed(st).ToList())
                    foreach (int mark in OpenMarks(st, p).ToList())
                    {
                        if (!Free(st, p, mark)) continue;
                        var options = Options(st, p, mark);
                        if (options.Count == 0) return false;
                        if (options.Count == 1) { Apply(st, options[0], p); steps++; moved = true; }
                    }
                foreach (int r in LooseShapes(st).ToList())
                {
                    int count = st.Loose.Count(i => shape[i] == shape[r]);
                    var spots = new List<(int Place, int Exits)>();
                    for (int q = 0; q < Layout.Places; q++)
                        if (st.Board[q] < 0)
                            foreach (int e in Turnings(exits[r]))
                                if (Enumerable.Range(0, Figure.RingDots).All(mark => (e >> mark & 1) == 0 || Enumerable.Range(0, Layout.Places).Any(t =>
                                    t != q && Bridges.MarkTowards(q, t) == mark && (st.Board[t] >= 0 ? Facing(st, t, q) : CanFace(st, t, q)))))
                                    spots.Add((q, e));
                    int places = spots.Select(s => s.Place).Distinct().Count();
                    if (places < count) return false;
                    if (spots.Count == count && places == count)
                    {
                        foreach (var (q, e) in spots) Apply(st, new Option(-1, q, st.Loose.First(i => shape[i] == shape[r]), e), -1);
                        steps += count;
                        moved = true;
                    }
                }
            }
            return true;
        }

        static bool Solved(State st)
        {
            if (st.Loose.Count > 0) return false;
            var placed = Placed(st).ToList();
            if (placed.Any(p => st.Used[p] != st.Exits[p])) return false;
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
            if (Counting ? Found >= cap : dead > GiveUp) return null;
            if (!Propagate(st)) { dead++; return null; }
            if (Solved(st))
            {
                if (!Counting) return st;
                Found++;
                return null;
            }
            (int Place, List<Option> Options)? best = null;
            foreach (int p in Placed(st))
                foreach (int mark in OpenMarks(st, p))
                {
                    var options = Options(st, p, mark);
                    if (best == null || options.Count < best.Value.Options.Count) best = (p, options);
                }
            if (best == null && st.Loose.Count > 0 && !Placed(st).Any())
            {
                int first = st.Loose[0];
                best = (-1, [.. from q in Enumerable.Range(0, Layout.Places) from e in Turnings(exits[first]) select new Option(-1, q, first, e)]);
            }
            if (best is not var (place, choices) || choices.Count == 0) { dead++; return null; }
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
                if (runes[i].Anchor is int place)
                {
                    start.Board[place] = i;
                    start.Exits[place] = exits[i];
                }
                else start.Loose.Add(i);
            var found = Search(start);
            int score = (int)Math.Floor(steps + 3 * branch + 6 * dead + 0.5);
            if (found == null) return new Reading(Difficulty.Impossible, score, steps, guesses, dead, null, null, null);
            var places = new int[runes.Count];
            var turns = new int[runes.Count];
            for (int p = 0; p < Layout.Places; p++)
            {
                if (found.Board[p] < 0) continue;
                int rune = found.Board[p];
                places[rune] = p;
                turns[rune] = Enumerable.Range(0, Figure.RingDots).First(t => Turn(exits[rune], t) == found.Exits[p]);
            }
            return new Reading(Rate(score), score, steps, guesses, dead, places, turns, found.Lines);
        }
    }
}
