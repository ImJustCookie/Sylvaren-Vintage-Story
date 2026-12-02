using System;
using System.Linq;
using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.FloorCircle;

public readonly record struct CircleView(int? Selected, int? LinkingFrom, int LinkingMark, bool Removing, (double X, double Y) Cursor, bool Guides);

public static class CirclePainter
{
    public const double CanvasSize = 448, PanelSize = 256, PanelRuneRadius = 0.38, Corner = 0.12;

    public static void DrawCircle(Context target, double size, Circle circle, CircleView view)
    {
        double u = size / CanvasSize, pixel = Ink.PixelSize(u, Ink.CanvasGrain);
        double W(double width) => Math.Max(width * Ink.Weight, pixel);
        double f = size / Layout.Size;
        (double X, double Y) At(int place) { var (x, z) = Layout.PlaceCentre(place); return (x * f, z * f); }
        double Letter(int place) => Layout.LetterRadius(circle.SizeAt(place)) * f;
        bool Written(int place) => !circle.FigureAt(place).IsEmpty;
        bool Doubled(int place) => circle.SizeAt(place) >= Layout.MaxSize;
        (double X, double Y) Mark(int place, int dot) { var (x, z) = Layout.DotCentre(place, dot, circle.SizeAt(place)); return (x * f, z * f); }

        Ink.Pixelated(target, size, pixel, ctx =>
        {
            ctx.PushGroup();
            var words = WordCircle.Of(circle).Select(w => (X: w.X * f, Y: w.Y * f, R: w.R * f, w.Runes)).ToList();
            BorderPainter.Border(ctx, circle.Trigger, size, u, W, words.Select(w => (w.X, w.Y, w.R)).ToList());
            BorderPainter.Words(ctx, size, u, W, words);

            ctx.LineWidth = W(2.8 * u);
            foreach (var (a, b) in circle.Lines)
            {
                bool lit = a == view.Selected || b == view.Selected;
                RunePainter.DrawLink(ctx, Mark(a, Bridges.MarkTowards(a, b)), Mark(b, Bridges.MarkTowards(b, a)),
                    Hand.Seed(RunePainter.PlaceSeed(a), RunePainter.PlaceSeed(b)), lit ? Ink.Highlight : null);
            }
            if (view.LinkingFrom is int from)
            {
                Ink.Use(ctx, view.Removing ? Ink.Erase : Ink.Highlight, 0.8);
                RunePainter.DrawLink(ctx, view.Removing ? At(from) : Mark(from, view.LinkingMark), view.Cursor, null);
            }

            ctx.Operator = Operator.Clear;
            for (int place = 0; place < Layout.Places; place++)
                if (Written(place)) Ink.FillCircle(ctx, At(place).X, At(place).Y, Letter(place) * (Doubled(place) ? 1.2 : 1.05));
            ctx.Operator = Operator.Over;
            ctx.PopGroupToSource();
            ctx.Paint();

            for (int place = 0; place < Layout.Places; place++)
            {
                var (x, y) = At(place);
                if (!Written(place))
                {
                    foreach (var anchor in circle.Anchors.Where(a => a.Place == place)) AnchorSign(ctx, anchor, f, W(1.5 * u));
                    if (!view.Guides) continue;
                    Ink.Use(ctx, Ink.Chalk, Ink.Guide);
                    Ink.StrokeCircle(ctx, x, y, Layout.RuneRadius * f, W(1.5 * u));
                }
                else
                {
                    double r = Letter(place);
                    RunePainter.DrawRune(ctx, x, y, r, Layout.Rotation(place), circle.FigureAt(place), W(Layout.RuneRadius * f * 0.09),
                        RunePainter.PlaceSeed(place), LetterCircle.Bold);
                    if (Doubled(place))
                    {
                        int seed = Hand.Seed(RunePainter.PlaceSeed(place), 11);
                        Ink.Use(ctx, Ink.Stroke(seed), 0.9);
                        Ink.StrokeCircle(ctx, x, y, r * 1.12, W(1.3 * u), seed);
                    }
                }
                Highlight(ctx, circle, view, place, x, y, (Written(place) ? Letter(place) : Layout.RuneRadius * f) * 1.4, W, u);
            }
        });
    }

    public static void DrawRune(Context target, double size, Figure figure, int place, Drag? drag, bool removing, (double X, double Y) cursor, bool cross)
    {
        double c = size / 2, r = size * PanelRuneRadius;
        Ink.Pixelated(target, size, Ink.PixelSize(size / PanelSize, Ink.PanelGrain), ctx =>
        {
            int seed = RunePainter.PlaceSeed(place);
            RunePainter.DrawRune(ctx, c, c, r, 0, figure, r * 0.07 * Ink.Weight, seed, LetterCircle.Guides);
            if (cross) Cross(ctx, size, seed);
            if (drag is not { Dots.Count: > 0 }) return;
            Ink.Use(ctx, removing ? Ink.Erase : Ink.Highlight, 0.85);
            ctx.LineWidth = r * 0.06 * Ink.Weight;
            foreach (var (a, b) in drag.Strokes()) RunePainter.DrawStroke(ctx, c, c, r, 0, a, b, seed, ownColour: false);
            var (lx, ly) = Layout.Rosette((c, c), r, 0, drag.Dots[^1]);
            ctx.NewPath();
            ctx.MoveTo(lx, ly);
            ctx.LineTo(cursor.X, cursor.Y);
            ctx.Stroke();
        });
    }

    static void AnchorSign(Context ctx, Anchor anchor, double f, double width)
    {
        var (cx, cz) = Layout.PlaceCentre(anchor.Place);
        var (tx, tz) = Layout.DotCentre(anchor.Place, anchor.Turn, 1);
        double r = Layout.RuneRadius * f * 0.55, turn = Math.Atan2(tz - cz, tx - cx);
        int sides = anchor.Slot + 3;
        ctx.SetSourceRGB(0, 1, 1);
        ctx.LineWidth = width;
        ctx.NewPath();
        for (int i = 0; i <= sides; i++) ctx.LineTo(cx * f + r * Math.Cos(turn + i * 2 * Math.PI / sides), cz * f + r * Math.Sin(turn + i * 2 * Math.PI / sides));
        ctx.MoveTo(cx * f, cz * f);
        ctx.LineTo(tx * f, tz * f);
        ctx.Stroke();
    }

    public static bool IsOnCross(double x, double y, double size) => x > size * (1 - Corner) && y < size * Corner;

    static void Cross(Context ctx, double size, int seed)
    {
        double a = size * (1 - Corner * 0.75), b = size * (1 - Corner * 0.25), top = size * Corner * 0.25, bottom = size * Corner * 0.75;
        var rng = new Random(Hand.Seed(seed, 13));
        Ink.Use(ctx, Ink.Chalk, Ink.Guide);
        ctx.LineWidth = size * 0.012 * Ink.Weight;
        ctx.NewPath();
        Ink.TraceHandLine(ctx, a, top, b, bottom, rng);
        ctx.Stroke();
        ctx.NewPath();
        Ink.TraceHandLine(ctx, b, top, a, bottom, rng);
        ctx.Stroke();
    }

    public static bool IsOnBorder(double x, double y, double size)
    {
        double fromCentre = Geometry.Distance((x, y), (size / 2, size / 2)) / size;
        return fromCentre >= BorderPainter.Inner - 0.03 && fromCentre <= 0.5;
    }

    static void Highlight(Context ctx, Circle circle, CircleView view, int place, double x, double y, double r, Func<double, double> W, double u)
    {
        if (place == view.Selected)
        {
            Ink.Use(ctx, Ink.Highlight, 0.9);
            Ink.StrokeCircle(ctx, x, y, r, W(2 * u));
            return;
        }
        bool hinted = view.LinkingFrom is int from
            ? view.Removing ? circle.HasLine(from, place) : Bridges.MarkTowards(from, place) == view.LinkingMark && Bridges.CanDraw(circle, from, place)
            : view.Selected is int selected && circle.HasLine(selected, place);
        if (!hinted) return;
        Ink.Use(ctx, view.LinkingFrom != null && view.Removing ? Ink.Erase : Ink.Highlight, 0.45);
        Ink.StrokeCircle(ctx, x, y, r, W(1.5 * u));
    }
}
