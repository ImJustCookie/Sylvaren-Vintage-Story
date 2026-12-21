using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;

namespace Sylvaren.FloorCircle;

public static class BorderPainter
{
    public const double Outer = Layout.OuterRing / Layout.Size, Inner = Layout.InnerRing / Layout.Size;

    public static void Border(Context ctx, Trigger trigger, double size, double u, Func<double, double> W, List<(double X, double Y, double R)> bites,
        ChalkInk ink, ChalkInk seamInk, int? gap = null, (double From, double To)? traced = null, bool seam = false)
    {
        (double X, double Y) c = (size / 2, size / 2);
        double outer = size * Outer;
        bool Bitten(double angle, double reach) => bites.Any(b => Geometry.Distance(Geometry.OnCircle(c, outer, angle), (b.X, b.Y)) < b.R + reach);

        ctx.PushGroup();
        Ink.Use(ctx, Ink.Stroke(1, ink), 0.9);
        Ink.StrokeCircle(ctx, c.X, c.Y, outer, W(5 * u), seed: 1, centred: true);
        Ink.Use(ctx, Ink.Stroke(2, ink), 0.9);
        Ink.StrokeCircle(ctx, c.X, c.Y, size * Inner, W(2.5 * u), seed: 2, centred: true);
        if (trigger == Trigger.Approach) Diamonds(ctx, size, u, Bitten, ink);
        if (trigger == Trigger.Step) Bramble(ctx, size, u, W, Bitten, ink);

        ctx.Operator = Operator.Clear;
        foreach (var (bx, by, br) in bites) Ink.FillCircle(ctx, bx, by, br);
        if (gap is int side)
        {
            double start = Gap.Centre(side) - Gap.Half;
            ctx.NewPath();
            ctx.Arc(c.X, c.Y, outer + 16 * u, start, start + 2 * Gap.Half);
            ctx.ArcNegative(c.X, c.Y, size * Inner - 4 * u, start + 2 * Gap.Half, start);
            ctx.ClosePath();
            ctx.Fill();
        }
        ctx.Operator = Operator.Over;
        if (gap is int closedBefore && seam)
        {
            double start = Gap.Centre(closedBefore) - Gap.Half;
            Ink.Use(ctx, Ink.Stroke(3, seamInk), 0.3);
            ctx.LineWidth = W(5 * u);
            ctx.NewPath();
            ctx.Arc(c.X, c.Y, outer, start, start + 2 * Gap.Half);
            ctx.Stroke();
            ctx.LineWidth = W(2.5 * u);
            ctx.NewPath();
            ctx.Arc(c.X, c.Y, size * Inner, start, start + 2 * Gap.Half);
            ctx.Stroke();
        }
        if (gap is int open && traced is var (from, to) && to > from)
        {
            double start = Gap.Centre(open) - Gap.Half;
            Ink.Use(ctx, Ink.Highlight, 0.95);
            ctx.LineWidth = W(5 * u);
            ctx.NewPath();
            ctx.Arc(c.X, c.Y, size * Gap.Radius / Layout.Size, start + from * 2 * Gap.Half, start + to * 2 * Gap.Half);
            ctx.Stroke();
        }
        ctx.PopGroupToSource();
        ctx.Paint();
    }

    // clipped, so a word's own arc closes the bite it made
    public static void Words(Context ctx, double size, double u, Func<double, double> W, List<(double X, double Y, double R, int Runes)> words, ChalkInk ink)
    {
        ctx.Save();
        ctx.NewPath();
        ctx.Arc(size / 2, size / 2, size * Outer, 0, 2 * Math.PI);
        ctx.Clip();
        foreach (var (x, y, r, runes) in words)
        {
            int seed = Hand.Seed((int)(x * 7), (int)(y * 7), 3);
            Ink.Use(ctx, Ink.Stroke(seed, ink), 0.95);
            Ink.StrokeCircle(ctx, x, y, r, W(3 * u), seed, centred: true);
            if (runes < 3) continue;
            Ink.Use(ctx, Ink.Stroke(seed + 1, ink), 0.8);
            Ink.StrokeCircle(ctx, x, y, r - 7 * u, W(1.3 * u), seed + 1, centred: true);
        }
        ctx.Restore();
    }

    static void Diamonds(Context ctx, double size, double u, Func<double, double, bool> bitten, ChalkInk ink)
    {
        const int Count = 20;
        const double HalfWidth = 0.028;
        double reach = 14 * u, outer = size * Outer;
        (double X, double Y) c = (size / 2, size / 2);
        Ink.Use(ctx, Ink.Stroke(79, ink), 0.95);
        for (int i = 0; i < Count; i++)
        {
            double a = 2 * Math.PI * (i + 0.5) / Count;
            if (bitten(a, reach)) continue;
            Fill(ctx, [Geometry.OnCircle(c, outer + reach, a), Geometry.OnCircle(c, outer, a + HalfWidth),
                Geometry.OnCircle(c, outer - reach, a), Geometry.OnCircle(c, outer, a - HalfWidth)]);
        }
    }

    static void Bramble(Context ctx, double size, double u, Func<double, double> W, Func<double, double, bool> bitten, ChalkInk ink)
    {
        const int Waves = 16, Steps = 720;
        double outer = size * Outer, amplitude = 7 * u, thorn = 11 * u;
        (double X, double Y) c = (size / 2, size / 2);
        Ink.Use(ctx, Ink.Stroke(82, ink), 0.9);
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
