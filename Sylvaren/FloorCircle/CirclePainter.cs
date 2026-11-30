using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.FloorCircle;

public readonly record struct CircleView(int? Selected, int? LinkingFrom, bool Removing, (double X, double Y) Cursor, bool Guides);

public static class CirclePainter
{
    public const double CanvasSize = 448, PanelSize = 256, PanelRuneRadius = 0.38, Corner = 0.12;
    const double Outer = Layout.OuterRing / Layout.Size, Inner = Layout.InnerRing / Layout.Size;

    public static void DrawCircle(Context target, double size, Circle circle, CircleView view)
    {
        double u = size / CanvasSize, pixel = Ink.PixelSize(u, Ink.CanvasGrain);
        double W(double width) => Math.Max(width * Ink.Weight, pixel);
        double f = size / Layout.Size;
        (double X, double Y) At(int place) { var (x, z) = Layout.PlaceCentre(place); return (x * f, z * f); }
        double Letter(int place) => Layout.LetterRadius(circle.SizeAt(place)) * f;
        bool Written(int place) => !circle.FigureAt(place).IsEmpty;
        bool Doubled(int place) => circle.SizeAt(place) >= Layout.MaxSize;

        Ink.Pixelated(target, size, pixel, ctx =>
        {
            ctx.PushGroup();
            var words = WordCircle.Of(circle).Select(w => (X: w.X * f, Y: w.Y * f, R: w.R * f, w.Runes)).ToList();
            Border(ctx, circle.Source, size, u, W, words.Select(w => (w.X, w.Y, w.R)).ToList());
            DrawWords(ctx, size, u, W, words);

            ctx.LineWidth = W(2.8 * u);
            foreach (var (a, b) in circle.Lines)
            {
                var avoid = Enumerable.Range(0, Layout.Places).Where(p => p != a && p != b && Written(p))
                    .Select(p => (At(p).X, At(p).Y, Letter(p) * 1.3)).ToList();
                bool lit = a == view.Selected || b == view.Selected;
                RunePainter.DrawLink(ctx, At(a), At(b), size / 2, Hand.Seed(RunePainter.PlaceSeed(a), RunePainter.PlaceSeed(b)), avoid, lit ? Ink.Highlight : null);
            }
            if (view.LinkingFrom is int from)
            {
                Ink.Use(ctx, view.Removing ? Ink.Erase : Ink.Highlight, 0.8);
                RunePainter.DrawLink(ctx, At(from), view.Cursor, size / 2, null, []);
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

    public static void DrawRune(Context target, double size, Figure figure, int place, Drag? drag, bool removing, (double X, double Y) cursor)
    {
        double c = size / 2, r = size * PanelRuneRadius;
        Ink.Pixelated(target, size, Ink.PixelSize(size / PanelSize, Ink.PanelGrain), ctx =>
        {
            int seed = RunePainter.PlaceSeed(place);
            RunePainter.DrawRune(ctx, c, c, r, 0, figure, r * 0.07 * Ink.Weight, seed, LetterCircle.Guides);
            if (!figure.IsEmpty) Cross(ctx, size, seed);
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
        return fromCentre >= Inner - 0.03 && fromCentre <= 0.5;
    }

    public static bool CanJoin(Circle circle, int a, int b) => a != b && !circle.FigureAt(a).IsEmpty && !circle.FigureAt(b).IsEmpty && !circle.HasLine(a, b);

    static void Highlight(Context ctx, Circle circle, CircleView view, int place, double x, double y, double r, Func<double, double> W, double u)
    {
        if (place == view.Selected)
        {
            Ink.Use(ctx, Ink.Highlight, 0.9);
            Ink.StrokeCircle(ctx, x, y, r, W(2 * u));
            return;
        }
        bool hinted = view.LinkingFrom is int from
            ? view.Removing ? circle.HasLine(from, place) : CanJoin(circle, from, place)
            : view.Selected is int selected && circle.HasLine(selected, place);
        if (!hinted) return;
        Ink.Use(ctx, view.LinkingFrom != null && view.Removing ? Ink.Erase : Ink.Highlight, 0.45);
        Ink.StrokeCircle(ctx, x, y, r, W(1.5 * u));
    }

    static void Border(Context ctx, Source source, double size, double u, Func<double, double> W, List<(double X, double Y, double R)> bites)
    {
        (double X, double Y) c = (size / 2, size / 2);
        double outer = size * Outer;
        bool Bitten(double angle, double reach) => bites.Any(b => Geometry.Distance(Geometry.OnCircle(c, outer, angle), (b.X, b.Y)) < b.R + reach);

        ctx.PushGroup();
        Ink.Use(ctx, Ink.Stroke(1), 0.9);
        Ink.StrokeCircle(ctx, c.X, c.Y, outer, W(5 * u), seed: 1, centred: true);
        Ink.Use(ctx, Ink.Stroke(2), 0.9);
        Ink.StrokeCircle(ctx, c.X, c.Y, size * Inner, W(2.5 * u), seed: 2, centred: true);
        if (source == Source.Self) Diamonds(ctx, size, u, Bitten);
        if (source == Source.Land) Bramble(ctx, size, u, W, Bitten);

        ctx.Operator = Operator.Clear;
        foreach (var (bx, by, br) in bites) Ink.FillCircle(ctx, bx, by, br);
        ctx.Operator = Operator.Over;
        ctx.PopGroupToSource();
        ctx.Paint();
    }

    // clipped to the border, so a word's own arc closes the bite it made; long words are doubled
    static void DrawWords(Context ctx, double size, double u, Func<double, double> W, List<(double X, double Y, double R, int Runes)> words)
    {
        ctx.Save();
        ctx.NewPath();
        ctx.Arc(size / 2, size / 2, size * Outer, 0, 2 * Math.PI);
        ctx.Clip();
        foreach (var (x, y, r, runes) in words)
        {
            int seed = Hand.Seed((int)(x * 7), (int)(y * 7), 3);
            Ink.Use(ctx, Ink.Stroke(seed), 0.95);
            Ink.StrokeCircle(ctx, x, y, r, W(3 * u), seed, centred: true);
            if (runes < 3) continue;
            Ink.Use(ctx, Ink.Stroke(seed + 1), 0.8);
            Ink.StrokeCircle(ctx, x, y, r - 7 * u, W(1.3 * u), seed + 1, centred: true);
        }
        ctx.Restore();
    }

    static void Diamonds(Context ctx, double size, double u, Func<double, double, bool> bitten)
    {
        const int Count = 20;
        const double HalfWidth = 0.028;
        double reach = 14 * u, outer = size * Outer;
        (double X, double Y) c = (size / 2, size / 2);
        Ink.Use(ctx, Ink.Stroke(79), 0.95);
        for (int i = 0; i < Count; i++)
        {
            double a = 2 * Math.PI * (i + 0.5) / Count;
            if (bitten(a, reach)) continue;
            Fill(ctx, [Geometry.OnCircle(c, outer + reach, a), Geometry.OnCircle(c, outer, a + HalfWidth),
                Geometry.OnCircle(c, outer - reach, a), Geometry.OnCircle(c, outer, a - HalfWidth)]);
        }
    }

    static void Bramble(Context ctx, double size, double u, Func<double, double> W, Func<double, double, bool> bitten)
    {
        const int Waves = 16, Steps = 720;
        double outer = size * Outer, amplitude = 7 * u, thorn = 11 * u;
        (double X, double Y) c = (size / 2, size / 2);
        Ink.Use(ctx, Ink.Stroke(82), 0.9);
        ctx.LineWidth = W(2.2 * u);

        bool drawing = false;
        for (int i = 0; i <= Steps; i++)
        {
            double a = 2 * Math.PI * i / Steps;
            if (bitten(a, amplitude + 3 * u))
            {
                if (drawing) ctx.Stroke();
                drawing = false;
                continue;
            }
            var (x, y) = Geometry.OnCircle(c, outer + amplitude * Math.Sin(a * Waves), a);
            if (drawing) ctx.LineTo(x, y);
            else
            {
                ctx.NewPath();
                ctx.MoveTo(x, y);
                drawing = true;
            }
        }
        if (drawing) ctx.Stroke();

        for (int i = 0; i < Waves; i++)
        {
            double outerCrest = 2 * Math.PI * (i + 0.25) / Waves, innerCrest = 2 * Math.PI * (i + 0.75) / Waves;
            if (!bitten(outerCrest, amplitude + thorn)) Thorn(ctx, c, outer + amplitude - 2 * u, thorn, outerCrest);
            if (!bitten(innerCrest, amplitude + thorn)) Thorn(ctx, c, outer - amplitude + 2 * u, -thorn, innerCrest);
        }
    }

    static void Thorn(Context ctx, (double X, double Y) c, double r, double height, double angle) =>
        Fill(ctx, [Geometry.OnCircle(c, r, angle - 0.03), Geometry.OnCircle(c, r + height, angle + 0.045), Geometry.OnCircle(c, r, angle + 0.03)]);

    static void Fill(Context ctx, IReadOnlyList<(double X, double Y)> corners)
    {
        ctx.NewPath();
        ctx.MoveTo(corners[0].X, corners[0].Y);
        foreach (var (x, y) in corners.Skip(1)) ctx.LineTo(x, y);
        ctx.ClosePath();
        ctx.Fill();
    }
}
