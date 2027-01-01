using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.FloorCircle;

public enum LetterCircle
{
    Guides,
    Bold,
}

public readonly record struct RuneInks(Func<int, int, ChalkInk> Stroke, Func<int, ChalkInk> Mark, ChalkInk Ring);

public static class RunePainter
{
    const double InnerArcScale = 0.78, DiscReach = 1.36, OpeningInDisc = 0.32;

    public static int PlaceSeed(int place) => Hand.Seed(place + 1, 1);

    public static void DrawRune(Context ctx, double cx, double cy, double r, double rotation, Figure figure, double lineWidth, int seed, LetterCircle letter,
        RuneInks? inks = null)
    {
        ctx.PushGroup();
        if (letter == LetterCircle.Guides)
        {
            Ink.Use(ctx, Ink.Chalk, Ink.Guide);
            Ink.StrokeCircle(ctx, cx, cy, r, lineWidth * 0.5);
            for (int dot = 0; dot < Figure.Dots; dot++)
            {
                var (x, y) = Layout.Rosette((cx, cy), r, rotation, dot);
                Ink.FillCircle(ctx, x, y, r * 0.07);
            }
        }
        else
        {
            Ink.Use(ctx, Ink.Stroke(Hand.Seed(seed, 99), inks?.Ring), 1);
            Ink.StrokeCircle(ctx, cx, cy, r, lineWidth, seed);
        }
        ctx.LineWidth = lineWidth;
        double arcScale = letter == LetterCircle.Bold ? InnerArcScale : 1;
        foreach (var (a, b) in figure.StrokePairs()) DrawStroke(ctx, cx, cy, r, rotation, a, b, seed, arcScale: arcScale, ink: inks?.Stroke(a, b));
        CutUnderMarks(ctx, cx, cy, r, rotation, figure, lineWidth);
        DrawMarks(ctx, cx, cy, r, rotation, figure, lineWidth, seed, inks);
        ctx.PopGroupToSource();
        ctx.Paint();
    }

    public static void DrawFlat(Context target, double cx, double cy, double r, double pixel, Figure figure, double lineWidth, LetterCircle letter, Ink.Colour colour)
    {
        // marks stick out of the letter
        double half = Math.Ceiling((r * DiscReach + lineWidth) / pixel) * pixel;
        target.Save();
        target.Translate(cx - half, cy - half);
        Ink.Pixelated(target, 2 * half, pixel, ctx =>
        {
            ctx.PushGroup();
            DrawRune(ctx, half, half, r, 0, figure, lineWidth, PlaceSeed(0), letter);
            using var drawn = ctx.PopGroup();
            Ink.Use(ctx, colour, 1);
            ctx.Mask(drawn);
        });
        target.Restore();
    }

    public static void DrawInDisc(Context ctx, double x, double y, double r, double rotation, Figure figure, Ink.Colour chalk, Action drawRune)
    {
        var openings = new List<(double X, double Y, double R)>();
        for (int dot = 0; dot < Figure.RingDots; dot++)
        {
            if (!Bridges.IsExit(figure, dot)) continue;
            var (mx, my) = Layout.Rosette((x, y), r, rotation, dot);
            var (ex, ey) = Layout.Rosette((x, y), r * DiscReach, rotation, dot);
            openings.Add((mx, my, MarkRadius(r, figure.MarkAt(dot)) + r * 0.12));
            openings.Add((ex, ey, r * OpeningInDisc));
        }
        ctx.PushGroup();
        Ink.Use(ctx, chalk, 1);
        Ink.FillCircle(ctx, x, y, r * DiscReach);
        ctx.PushGroup();
        drawRune();
        ctx.PopGroupToSource();
        ctx.Operator = Operator.DestOut;
        ctx.Paint();
        ctx.Operator = Operator.Clear;
        foreach (var (ox, oy, reach) in openings) Ink.FillCircle(ctx, ox, oy, reach);
        ctx.Operator = Operator.Over;
        ctx.NewPath();
        foreach (var (ox, oy, reach) in openings)
        {
            ctx.NewSubPath();
            ctx.Arc(ox, oy, reach, 0, 2 * Math.PI);
        }
        ctx.Clip();
        drawRune();
        ctx.PopGroupToSource();
        ctx.Paint();
    }

    public static void DrawStroke(Context ctx, double cx, double cy, double r, double rotation, int a, int b, int runeSeed,
        bool ownColour = true, double arcScale = 1, ChalkInk? ink = null)
    {
        int seed = Hand.Seed(runeSeed, a, b);
        if (ownColour) Ink.Use(ctx, Ink.Stroke(seed, ink), 1);
        var rng = new Random(seed);
        ctx.NewPath();
        if (a < Figure.RingDots && b < Figure.RingDots)
        {
            int start = b == (a + 1) % Figure.RingDots ? a : b;
            double angle = rotation - Math.PI / 2 + start * Math.PI / 3;
            double overStart = Hand.Jitter(rng, 0.04 * Ink.Roughness), overEnd = Hand.Jitter(rng, 0.04 * Ink.Roughness);
            Ink.TraceWobblyArc(ctx, cx, cy, r * arcScale, angle - overStart, Math.PI / 3 + overStart + overEnd, runeSeed);
        }
        else
        {
            var (ax, ay) = Layout.Rosette((cx, cy), r, rotation, a);
            var (bx, by) = Layout.Rosette((cx, cy), r, rotation, b);
            Ink.TraceHandLine(ctx, ax, ay, bx, by, rng);
        }
        ctx.Stroke();
    }

    public static void DrawLink(Context ctx, (double X, double Y) a, (double X, double Y) b, int? seed, Ink.Colour? colour = null)
    {
        double qx = (a.X + b.X) / 2, qy = (a.Y + b.Y) / 2;
        if (seed is int s)
        {
            Ink.Use(ctx, colour ?? Ink.Stroke(s), 1);
            var rng = new Random(s);
            double wobble = 0.02 * Geometry.Distance(a, b) * Ink.Roughness;
            qx += Hand.Jitter(rng, wobble);
            qy += Hand.Jitter(rng, wobble);
        }
        ctx.NewPath();
        ctx.MoveTo(a.X, a.Y);
        Ink.QuadraticTo(ctx, a, (qx, qy), b);
        ctx.Stroke();
    }

    static void CutUnderMarks(Context ctx, double cx, double cy, double r, double rotation, Figure figure, double lineWidth)
    {
        ctx.Operator = Operator.Clear;
        foreach (var (dot, mark) in MarksOf(figure))
        {
            var (x, y) = Layout.Rosette((cx, cy), r, rotation, dot);
            Ink.FillCircle(ctx, x, y, MarkRadius(r, mark) + lineWidth);
        }
        ctx.Operator = Operator.Over;
    }

    static void DrawMarks(Context ctx, double cx, double cy, double r, double rotation, Figure figure, double lineWidth, int seed, RuneInks? inks)
    {
        foreach (var (dot, mark) in MarksOf(figure))
        {
            var (x, y) = Layout.Rosette((cx, cy), r, rotation, dot);
            int markSeed = Hand.Seed(seed, dot);
            Ink.Use(ctx, Ink.Stroke(markSeed, inks?.Mark(dot)), 1);
            switch (mark)
            {
                case Mark.Dot:
                case Mark.BigDot:
                    Ink.FillCircle(ctx, x, y, MarkRadius(r, mark));
                    break;
                case Mark.Ring:
                    Ink.StrokeCircle(ctx, x, y, r * 0.33, lineWidth, markSeed);
                    break;
                case Mark.DoubleRing:
                    Ink.StrokeCircle(ctx, x, y, r * 0.33, lineWidth, markSeed);
                    Ink.StrokeCircle(ctx, x, y, r * 0.2, lineWidth, Hand.Seed(markSeed, 1));
                    break;
            }
        }
    }

    static IEnumerable<(int Dot, Mark Mark)> MarksOf(Figure figure)
    {
        for (int dot = 0; dot < Figure.Dots; dot++)
            if (figure.MarkAt(dot) != Mark.None) yield return (dot, figure.MarkAt(dot));
    }

    public static double MarkRadius(double r, Mark mark) => r * mark switch { Mark.Dot => 0.07, Mark.BigDot => 0.17, _ => 0.33 };
}
