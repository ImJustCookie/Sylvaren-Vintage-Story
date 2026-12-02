using System.Collections.Generic;
using System.Linq;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Core.Spells;

public enum PatternFault
{
    Shape,
    Broken,
    TooEasy,
    TooHard,
    TooManySolutions,
}

// Places and Turns per slot, Anchors are slot numbers
public sealed record SpellPattern(int[] Places, int[] Turns, (int A, int B)[] Lines, int[] Anchors)
{
    const int MaxScore = 150, MaxSolutions = 3;

    public static Figure ExitFigure(int exits) =>
        Enumerable.Range(0, Figure.RingDots).Where(dot => (exits >> dot & 1) == 1).Aggregate(default(Figure), (figure, dot) => figure.WithMark(dot, Mark.Dot));

    public IEnumerable<Anchor> Given() => Anchors.Select(slot => new Anchor(Places[slot], slot, Turns[slot]));

    public PatternFault? Check(Spell spell, IReadOnlyDictionary<string, int> exits)
    {
        int slots = spell.Slots.Count;
        if (Places.Length != slots || Turns.Length != slots || Places.Distinct().Count() != slots || Places.Any(p => p < 0 || p >= Layout.Places)) return PatternFault.Shape;
        if (Anchors.Distinct().Count() != Anchors.Length || Anchors.Any(a => a < 0 || a >= slots)) return PatternFault.Shape;
        if (spell.Slots.Any(slot => !slot.All(exits.ContainsKey) || slot.Select(code => exits[code]).Distinct().Count() != 1)) return PatternFault.Shape;

        var shapes = spell.Slots.Select(slot => ExitFigure(exits[slot[0]])).ToList();
        var circle = new Circle();
        var board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        for (int i = 0; i < slots; i++)
        {
            circle.SetFigure(Places[i], shapes[i].Turned(Turns[i]));
            board[Places[i]] = i;
        }
        if (Puzzle.SmallestSizes(board, Lines) is not { } sizes) return PatternFault.Broken;
        foreach (int p in Places) circle.SetSize(p, sizes[p]);
        foreach (var (a, b) in Lines)
        {
            if (!Bridges.CanDraw(circle, a, b)) return PatternFault.Broken;
            circle.AddLine(a, b);
        }
        if (Bridges.Faults(circle).Count > 0) return PatternFault.Broken;

        PuzzleRune[] runes = [.. Enumerable.Range(0, slots).Select(i => Anchors.Contains(i) ? new PuzzleRune(circle.FigureAt(Places[i]), Places[i]) : new PuzzleRune(shapes[i], null))];
        var reading = Puzzle.Solve(runes);
        if (reading.Difficulty is Difficulty.Easy or Difficulty.Medium) return PatternFault.TooEasy;
        if (reading.Difficulty == Difficulty.Impossible || reading.Score > MaxScore) return PatternFault.TooHard;
        return Puzzle.Count(runes, MaxSolutions + 1) > MaxSolutions ? PatternFault.TooManySolutions : null;
    }
}
