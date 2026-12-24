using System;
using System.Collections.Generic;
using System.Numerics;

namespace Sylvaren.Core.Runes;

public enum Mark : byte
{
    None,
    Dot,
    BigDot,
    Ring,
    DoubleRing,
}

// 6 dots around (clockwise from the top) + 1 in the middle
public readonly record struct Figure(ushort Strokes, uint Marks)
{
    public const int RingDots = 6;
    public const int Dots = 7;
    public const int Middle = 6;
    public const int StrokeCount = 12;

    const int MarkBits = 3;

    public bool IsEmpty => Strokes == 0 && Marks == 0;

    public bool IsValid => !IsEmpty && Strokes >> StrokeCount == 0 && Marks >> (Dots * MarkBits) == 0 && AllMarksKnown();

    // arcs 0-5, spokes 6-11
    public static int? StrokeIndex(int a, int b)
    {
        if (a < 0 || b < 0 || a >= Dots || b >= Dots || a == b) return null;
        if (a == Middle) return RingDots + b;
        if (b == Middle) return RingDots + a;
        if (b == (a + 1) % RingDots) return a;
        if (a == (b + 1) % RingDots) return b;
        return null;
    }

    public static (int A, int B) StrokeEnds(int index) =>
        index < RingDots ? (index, (index + 1) % RingDots) : (index - RingDots, Middle);

    public bool Has(int a, int b) => StrokeIndex(a, b) is int i && (Strokes & (1 << i)) != 0;

    public Figure With(int a, int b) => this with { Strokes = (ushort)(Strokes | Bit(a, b)) };

    public Figure Without(int a, int b) => this with { Strokes = (ushort)(Strokes & ~Bit(a, b)) };

    public IEnumerable<(int A, int B)> StrokePairs()
    {
        for (int i = 0; i < StrokeCount; i++)
            if ((Strokes & (1 << i)) != 0) yield return StrokeEnds(i);
    }

    public Figure Turned(int turns)
    {
        turns = (turns % RingDots + RingDots) % RingDots;
        var turned = default(Figure).WithMark(Middle, MarkAt(Middle));
        for (int dot = 0; dot < RingDots; dot++)
            turned = turned.WithMark((dot + turns) % RingDots, MarkAt(dot));
        foreach (var (a, b) in StrokePairs())
            turned = turned.With(a == Middle ? a : (a + turns) % RingDots, b == Middle ? b : (b + turns) % RingDots);
        return turned;
    }

    public Mark MarkAt(int dot) => (Mark)((Marks >> (dot * MarkBits)) & 7u);

    public Figure WithMark(int dot, Mark mark) =>
        this with { Marks = (Marks & ~(7u << (dot * MarkBits))) | ((uint)mark << (dot * MarkBits)) };

    public Figure WithNextMark(int dot) => WithMark(dot, MarkAt(dot) == Mark.DoubleRing ? Mark.None : MarkAt(dot) + 1);

    public static int ChalkFor(Figure from, Figure to)
    {
        int chalk = BitOperations.PopCount((uint)(to.Strokes & ~from.Strokes));
        for (int dot = 0; dot < Dots; dot++)
            if (to.MarkAt(dot) != Mark.None && to.MarkAt(dot) != from.MarkAt(dot)) chalk++;
        return chalk;
    }

    static int Bit(int a, int b) =>
        1 << (StrokeIndex(a, b) ?? throw new ArgumentException($"no stroke joins dots {a} and {b}"));

    bool AllMarksKnown()
    {
        for (int dot = 0; dot < Dots; dot++)
            if (MarkAt(dot) > Mark.DoubleRing) return false;
        return true;
    }
}
