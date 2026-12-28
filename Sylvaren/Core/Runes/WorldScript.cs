using System;
using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Runes;

public sealed class WorldScript
{
    const int MinStrokes = 4;
    const int MaxStrokes = 6;

    readonly Dictionary<Figure, Rune> runeByFigure = [];
    readonly Dictionary<string, Figure> figureByCode = [];

    public WorldScript(long seed) : this(seed, new Dictionary<string, int>()) { }

    // kept: figures the world already has, the others are drawn around them and around the players' names
    public WorldScript(long seed, IReadOnlyDictionary<string, int> exits, IReadOnlyDictionary<string, Figure>? kept = null, IEnumerable<Figure>? names = null)
    {
        var taken = (names ?? []).SelectMany(Turns).ToHashSet();
        foreach (var rune in Rune.All)
            if (kept != null && kept.TryGetValue(rune.Code, out var figure) && Claim(figure, rune)) figureByCode[rune.Code] = figure;
        foreach (var rune in Rune.All)
        {
            if (figureByCode.ContainsKey(rune.Code)) continue;
            var random = new Random(Hash(seed, rune.Code));
            Figure figure;
            do figure = exits.TryGetValue(rune.Code, out int marks) ? Marked(Strokes(random), marks, random) : Draw(random);
            while (taken.Contains(figure) || !Claim(figure, rune));
            figureByCode[rune.Code] = figure;
        }
    }

    public Figure FigureOf(string code) => figureByCode[code];

    public Rune? Read(Figure figure) => runeByFigure.GetValueOrDefault(figure);

    bool Claim(Figure figure, Rune rune)
    {
        var turns = Turns(figure);
        if (turns.Any(runeByFigure.ContainsKey)) return false;
        foreach (var turned in turns) runeByFigure[turned] = rune;
        return true;
    }

    internal static HashSet<Figure> Turns(Figure figure) => [.. Enumerable.Range(0, Figure.RingDots).Select(figure.Turned)];

    static Figure Marked(Figure figure, int exits, Random random)
    {
        for (int dot = 0; dot < Figure.RingDots; dot++)
            if ((exits >> dot & 1) == 1) figure = figure.WithMark(dot, AnyMark(random));
        return random.Next(2) == 0 ? figure.WithMark(Figure.Middle, AnyMark(random)) : figure;
    }

    internal static Figure Draw(Random random)
    {
        var figure = Strokes(random);
        for (int marks = random.Next(1, 3); marks > 0;)
        {
            int dot = random.Next(Figure.Dots);
            if (figure.MarkAt(dot) != Mark.None) continue;
            figure = figure.WithMark(dot, AnyMark(random));
            marks--;
        }
        return figure;
    }

    static Figure Strokes(Random random)
    {
        var figure = default(Figure);

        var reached = new List<int> { random.Next(Figure.Dots) };
        for (int strokes = random.Next(MinStrokes, MaxStrokes + 1); strokes > 0;)
        {
            int a = reached[random.Next(reached.Count)], b = random.Next(Figure.Dots);
            if (Figure.StrokeIndex(a, b) is null || figure.Has(a, b)) continue;
            figure = figure.With(a, b);
            if (!reached.Contains(b)) reached.Add(b);
            strokes--;
        }
        return figure;
    }

    static Mark AnyMark(Random random) => (Mark)random.Next((int)Mark.Dot, (int)Mark.DoubleRing + 1);

    // string.GetHashCode changes between runs, worlds need the same script every time
    internal static int Hash(long seed, string text)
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
