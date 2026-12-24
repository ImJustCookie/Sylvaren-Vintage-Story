using System.Collections.Generic;

namespace Sylvaren.Core.Runes;

public sealed class Drag
{
    readonly List<int> dots = [];

    public IReadOnlyList<int> Dots => dots;

    public void Over(int dot)
    {
        if (dots.Count > 0 && dots[^1] == dot) return;
        if (dots.Count > 0 && Between(dots[^1], dot) is int via)
        {
            int before = dots.Count;
            Over(via);
            if (dots.Count != before) Over(dot);
            return;
        }
        if (dots.Count >= 2 && dots[^2] == dot)
        {
            dots.RemoveAt(dots.Count - 1);
            return;
        }
        if (dots.Count > 0 && Drawn(dots[^1], dot)) return;
        dots.Add(dot);
    }

    public IEnumerable<(int A, int B)> Strokes()
    {
        for (int i = 1; i < dots.Count; i++) yield return (dots[i - 1], dots[i]);
    }

    public Figure Onto(Figure figure)
    {
        foreach (var (a, b) in Strokes()) figure = figure.With(a, b);
        return figure;
    }

    static int? Between(int a, int b)
    {
        if (Figure.StrokeIndex(a, b) is not null) return null;
        return ((b - a + Figure.RingDots) % Figure.RingDots) switch
        {
            2 => (a + 1) % Figure.RingDots,
            4 => (a + Figure.RingDots - 1) % Figure.RingDots,
            _ => Figure.Middle,
        };
    }

    bool Drawn(int a, int b)
    {
        for (int i = 1; i < dots.Count; i++)
            if ((dots[i - 1] == a && dots[i] == b) || (dots[i - 1] == b && dots[i] == a)) return true;
        return false;
    }
}
