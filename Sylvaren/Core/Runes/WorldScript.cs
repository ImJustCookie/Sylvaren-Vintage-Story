using System;
using System.Collections.Generic;

namespace Sylvaren.Core.Runes;

public sealed class WorldScript
{
    const int MinStrokes = 4;
    const int MaxStrokes = 6;

    readonly Dictionary<Figure, Rune> runeByFigure = [];
    readonly Dictionary<string, Figure> figureByCode = [];
    readonly Dictionary<RuneKind, (int Dot, Mark Mark)> familyMarks = [];

    public WorldScript(long seed)
    {
        var taken = new HashSet<(int, Mark)>();
        foreach (var kind in Enum.GetValues<RuneKind>())
        {
            var random = new Random(Hash(seed, "kind:" + kind));
            (int, Mark) mark;
            do mark = (random.Next(Figure.Dots), AnyMark(random));
            while (!taken.Add(mark));
            familyMarks[kind] = mark;
        }

        foreach (var rune in Rune.All)
        {
            var random = new Random(Hash(seed, rune.Code));
            Figure figure;
            do figure = Draw(random, familyMarks[rune.Kind]);
            while (!runeByFigure.TryAdd(figure, rune));
            figureByCode[rune.Code] = figure;
        }
    }

    public Figure FigureOf(string code) => figureByCode[code];

    public Rune? Read(Figure figure) => runeByFigure.GetValueOrDefault(figure);

    public (int Dot, Mark Mark) FamilyMarkOf(RuneKind kind) => familyMarks[kind];

    static Figure Draw(Random random, (int Dot, Mark Mark) familyMark)
    {
        var figure = default(Figure).WithMark(familyMark.Dot, familyMark.Mark);

        var reached = new List<int> { random.Next(Figure.Dots) };
        for (int strokes = random.Next(MinStrokes, MaxStrokes + 1); strokes > 0;)
        {
            int a = reached[random.Next(reached.Count)], b = random.Next(Figure.Dots);
            if (Figure.StrokeIndex(a, b) is null || figure.Has(a, b)) continue;
            figure = figure.With(a, b);
            if (!reached.Contains(b)) reached.Add(b);
            strokes--;
        }

        for (int marks = random.Next(1, 3); marks > 0;)
        {
            int dot = random.Next(Figure.Dots);
            if (figure.MarkAt(dot) != Mark.None) continue;
            figure = figure.WithMark(dot, AnyMark(random));
            marks--;
        }
        return figure;
    }

    static Mark AnyMark(Random random) => (Mark)random.Next((int)Mark.Dot, (int)Mark.DoubleRing + 1);

    // string.GetHashCode changes between runs, worlds need the same script every time
    static int Hash(long seed, string text)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (byte b in BitConverter.GetBytes(seed)) h = (h ^ b) * 16777619;
            foreach (char c in text) h = (h ^ c) * 16777619;
            return (int)h;
        }
    }
}
