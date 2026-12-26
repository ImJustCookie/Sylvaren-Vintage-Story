using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;

namespace Sylvaren.FloorCircle;

// Traced: how much of the gap the closing stroke covers; Closed: kindling, the gap is not drawn
public readonly record struct CircleView(int? Selected, int? LinkingFrom, int LinkingMark, bool Removing, (double X, double Y) Cursor, bool Guides,
    (double From, double To)? Traced = null, bool Closed = false, int? MovingFrom = null);

public static class CirclePainter
{
    public const double CanvasSize = 448, PanelSize = 256, PanelRuneRadius = 0.38, Corner = 0.12;

    // the outer ring, past this share of the radius, wears slower
    const double Rim = 0.88;

    const double SigilReach = 0.44;

    const double Disc = 1.36, Opening = 0.32;

    public static void DrawCircle(Context target, double size, Circle circle, CircleView view)
    {
        double u = size / CanvasSize, pixel = Ink.PixelSize(u, Ink.CanvasGrain);
        double W(double width) => Math.Max(width * Ink.Weight, pixel);
        double f = size / Layout.Size;
        int? landing = view.MovingFrom is int moving && Layout.PlaceAt(view.Cursor.X / f, view.Cursor.Y / f) is int under && circle.CanMove(moving, under) ? under : null;
        (double X, double Y) At(int place) { if (place == view.MovingFrom) return view.Cursor; var (x, z) = Layout.PlaceCentre(place); return (x * f, z * f); }
        double Letter(int place) => Layout.LetterRadius(circle.SizeAt(place)) * f;
        bool Written(int place) => !circle.FigureAt(place).IsEmpty;
        bool Doubled(int place) => circle.SizeAt(place) >= Layout.MaxSize;
        (double X, double Y) Mark(int place, int dot) { var (x, z) = Layout.DotCentre(place, dot, circle.SizeAt(place)); return (x * f, z * f); }

        double wear = Spell.WornOut(circle) ? 1 : Spell.Of(circle) is { } spell ? 0.8 * circle.Casts / spell.Uses : 0;
        Ink.Pixelated(target, size, pixel, ctx =>
        {
            ctx.PushGroup();
            var words = WordCircle.Of(circle).Select(w => (X: w.X * f, Y: w.Y * f, R: w.R * f, w.Runes)).ToList();
            int? gap = circle.Spell != null && !circle.IsMeditation && !circle.Armed && !view.Closed ? circle.Gap : null;
            if (circle.IsMeditation) Sigil(ctx, size, u, W, circle.Tilt, circle.BorderInk);
            else
            {
                BorderPainter.Border(ctx, circle.Trigger, size, u, W, words.Select(w => (w.X, w.Y, w.R)).ToList(), circle.BorderInk, circle.SeamInk, gap, view.Traced, circle.Casts > 0);
                BorderPainter.Words(ctx, size, u, W, words, circle.BorderInk);
            }

            ctx.LineWidth = W(2.8 * u);
            foreach (var (a, b) in circle.Lines)
            {
                if (a == view.MovingFrom || b == view.MovingFrom) continue;
                bool lit = a == view.Selected || b == view.Selected;
                int seed = Hand.Seed(RunePainter.PlaceSeed(a), RunePainter.PlaceSeed(b));
                RunePainter.DrawLink(ctx, Mark(a, Bridges.MarkTowards(a, b)), Mark(b, Bridges.MarkTowards(b, a)), seed,
                    lit ? Ink.Highlight : Ink.Stroke(seed, circle.LineInk(a, b)));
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
                if (place == view.MovingFrom)
                {
                    var (left, top) = Layout.PlaceCentre(place);
                    Ink.Use(ctx, Ink.Chalk, Ink.Guide);
                    Ink.StrokeCircle(ctx, left * f, top * f, Layout.RuneRadius * f, W(1.5 * u));
                }
                if (!Written(place))
                {
                    if (!view.Guides) continue;
                    Ink.Use(ctx, Ink.Chalk, Ink.Guide);
                    Ink.StrokeCircle(ctx, x, y, Layout.RuneRadius * f, W(1.5 * u));
                }
                else
                {
                    double r = Letter(place);
                    int at = place;
                    var inks = new RuneInks((a, b) => circle.LaidStrokeInk(at, a, b), dot => circle.LaidMarkInk(at, dot), circle.RuneInk(place));
                    void Rune() => RunePainter.DrawRune(ctx, x, y, r, Layout.Rotation(place == view.MovingFrom ? landing ?? place : place), circle.FigureAt(place),
                        W(Layout.RuneRadius * f * 0.09), RunePainter.PlaceSeed(place), LetterCircle.Bold, inks);
                    bool given = circle.IsAnchored(place);
                    if (given) Negative(ctx, x, y, r, Layout.Rotation(place), circle.FigureAt(place), Ink.Stroke(Hand.Seed(RunePainter.PlaceSeed(place), 17), inks.Ring), Rune);
                    else Rune();
                    if (Doubled(place) && !given)
                    {
                        int seed = Hand.Seed(RunePainter.PlaceSeed(place), 11);
                        Ink.Use(ctx, Ink.Stroke(seed, inks.Ring), 0.9);
                        Ink.StrokeCircle(ctx, x, y, r * 1.12, W(1.3 * u), seed);
                    }
                }
                Highlight(ctx, circle, view, place, landing, x, y, (Written(place) ? Letter(place) : Layout.RuneRadius * f) * 1.4, W, u);
            }
        }, wear > 0 ? (x, y) => Math.Sqrt((x - 0.5) * (x - 0.5) + (y - 0.5) * (y - 0.5)) * 2 > Rim ? wear * 0.6 : wear : null);
    }

    public static void DrawRune(Context target, double size, Figure figure, int place, Drag? drag, bool removing, (double X, double Y) cursor, bool cross, bool locked,
        RuneInks? inks = null)
    {
        double c = size / 2, r = size * PanelRuneRadius;
        Ink.Pixelated(target, size, Ink.PixelSize(size / PanelSize, Ink.PanelGrain), ctx =>
        {
            int seed = RunePainter.PlaceSeed(place);
            RunePainter.DrawRune(ctx, c, c, r, 0, figure, r * 0.07 * Ink.Weight, seed, LetterCircle.Guides, inks);
            if (cross) Cross(ctx, size, seed);
            if (locked || drag is not { Dots.Count: > 0 }) return;
            Ink.Use(ctx, removing ? Ink.Erase : Ink.Highlight, 0.85);
            ctx.LineWidth = r * 0.06 * Ink.Weight;
            foreach (var (a, b) in drag.Strokes()) RunePainter.DrawStroke(ctx, c, c, r, 0, a, b, seed, ownColour: false);
            var (lx, ly) = Layout.Rosette((c, c), r, 0, drag.Dots[^1]);
            ctx.NewPath();
            ctx.MoveTo(lx, ly);
            ctx.LineTo(cursor.X, cursor.Y);
            ctx.Stroke();
        });
        if (!locked) return;
        target.SetSourceRGBA(0.2, 0.2, 0.2, 0.6);
        target.Rectangle(0, 0, size, size);
        target.Fill();
    }

    // the rune left blank in a disc of chalk, open where lines can join
    static void Negative(Context ctx, double x, double y, double r, double rotation, Figure figure, Ink.Colour chalk, Action rune)
    {
        var openings = new List<(double X, double Y, double R)>();
        for (int dot = 0; dot < Figure.RingDots; dot++)
        {
            if (!Bridges.IsExit(figure, dot)) continue;
            var (mx, my) = Layout.Rosette((x, y), r, rotation, dot);
            var (ex, ey) = Layout.Rosette((x, y), r * Disc, rotation, dot);
            openings.Add((mx, my, RunePainter.MarkRadius(r, figure.MarkAt(dot)) + r * 0.12));
            openings.Add((ex, ey, r * Opening));
        }
        ctx.PushGroup();
        Ink.Use(ctx, chalk, 1);
        Ink.FillCircle(ctx, x, y, r * Disc);
        ctx.PushGroup();
        rune();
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
        rune();
        ctx.PopGroupToSource();
        ctx.Paint();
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

    static void Highlight(Context ctx, Circle circle, CircleView view, int place, int? landing, double x, double y, double r, Func<double, double> W, double u)
    {
        if (place == view.Selected)
        {
            Ink.Use(ctx, Ink.Highlight, 0.9);
            Ink.StrokeCircle(ctx, x, y, r, W(2 * u));
            return;
        }
        bool hinted = place == landing || (view.LinkingFrom is int from
            ? view.Removing ? circle.HasLine(from, place) : Bridges.MarkTowards(from, place) == view.LinkingMark && Bridges.CanDraw(circle, from, place)
            : view.MovingFrom == null && view.Selected is int selected && circle.HasLine(selected, place));
        if (!hinted) return;
        Ink.Use(ctx, view.LinkingFrom != null && view.Removing ? Ink.Erase : Ink.Highlight, 0.45);
        Ink.StrokeCircle(ctx, x, y, r, W(1.5 * u));
    }

    static void Sigil(Context ctx, double size, double u, Func<double, double> W, int tilt, ChalkInk ink)
    {
        double c = size / 2;
        var rng = new Random(Hand.Seed(tilt, 5));
        ctx.LineWidth = W(4 * u);
        for (int side = 0; side < 8; side++)
        {
            double from = tilt + side % 2 * 45 + side / 2 * 90;
            var (ax, ay) = Geometry.OnCircle((c, c), size * SigilReach, from * Math.PI / 180);
            var (bx, by) = Geometry.OnCircle((c, c), size * SigilReach, (from + 90) * Math.PI / 180);
            Ink.Use(ctx, Ink.Stroke(side + 1, ink), 0.9);
            ctx.NewPath();
            Ink.TraceHandLine(ctx, ax, ay, bx, by, rng);
            ctx.Stroke();
        }
    }
}
