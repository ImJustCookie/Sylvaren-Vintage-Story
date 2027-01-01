using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;

namespace Sylvaren.FloorCircle;

sealed class BorderPainter(Context ctx, double size, double pixel, Circle circle, IReadOnlyList<(double X, double Y, double R, int Runes)> words)
{
    public const double Outer = Layout.OuterRing / Layout.Size, Inner = Layout.InnerRing / Layout.Size;

    readonly (double X, double Y) centre = (size / 2, size / 2);
    readonly double unit = size / CirclePainter.CanvasSize, outer = size * Outer, inner = size * Inner;

    double Width(double width) => Math.Max(width * unit * Ink.Weight, pixel);

    bool IsRitual => Spell.Of(circle) is { IsRitual: true };

    public void Draw(bool isOpen, (double From, double To)? traced)
    {
        ctx.PushGroup();
        Rings();
        if (circle.Trigger == Trigger.Approach) Diamonds();
        if (circle.Trigger == Trigger.Step) Bramble();
        ctx.Operator = Operator.Clear;
        foreach (var word in words) Ink.FillCircle(ctx, word.X, word.Y, word.R);
        if (isOpen) CutGap();
        ctx.Operator = Operator.Over;
        if (isOpen && circle.IsBurnt) TraceOfLastSeam();
        if (isOpen && traced is var (from, to) && to > from) NewSeam(from, to);
        ctx.PopGroupToSource();
        ctx.Paint();
        RingsRoundWords();
    }

    void Rings()
    {
        Ink.Use(ctx, Ink.Stroke(1, circle.BorderInk), 0.9);
        Ink.StrokeCircle(ctx, centre.X, centre.Y, outer, Width(5), seed: 1, centred: true);
        if (IsRitual) return;
        Ink.Use(ctx, Ink.Stroke(2, circle.BorderInk), 0.9);
        Ink.StrokeCircle(ctx, centre.X, centre.Y, inner, Width(2.5), seed: 2, centred: true);
    }

    double GapStart => Gap.Centre(circle.Gap) - Gap.Half;

    void CutGap()
    {
        ctx.NewPath();
        ctx.Arc(centre.X, centre.Y, outer + 16 * unit, GapStart, GapStart + 2 * Gap.Half);
        ctx.ArcNegative(centre.X, centre.Y, inner - 4 * unit, GapStart + 2 * Gap.Half, GapStart);
        ctx.ClosePath();
        ctx.Fill();
    }

    void TraceOfLastSeam()
    {
        Ink.Use(ctx, Ink.Stroke(3, circle.SeamInk), 0.3);
        ArcInGap(outer, 5, 0, 1);
        ArcInGap(inner, 2.5, 0, 1);
    }

    void NewSeam(double from, double to)
    {
        Ink.Use(ctx, Ink.Highlight, 0.95);
        ArcInGap(IsRitual ? outer : size * Gap.RadiusOfBorder / Layout.Size, 5, from, to);
    }

    void ArcInGap(double radius, double width, double from, double to)
    {
        ctx.LineWidth = Width(width);
        ctx.NewPath();
        ctx.Arc(centre.X, centre.Y, radius, GapStart + from * 2 * Gap.Half, GapStart + to * 2 * Gap.Half);
        ctx.Stroke();
    }

    void RingsRoundWords()
    {
        ctx.Save();
        ctx.NewPath();
        ctx.Arc(centre.X, centre.Y, outer, 0, 2 * Math.PI);
        ctx.Clip();
        foreach (var (x, y, r, runes) in words)
        {
            int seed = Hand.Seed((int)(x * 7), (int)(y * 7), 3);
            Ink.Use(ctx, Ink.Stroke(seed, circle.BorderInk), 0.95);
            Ink.StrokeCircle(ctx, x, y, r, Width(3), seed, centred: true);
            if (runes < 3) continue;
            Ink.Use(ctx, Ink.Stroke(seed + 1, circle.BorderInk), 0.8);
            Ink.StrokeCircle(ctx, x, y, r - 7 * unit, Width(1.3), seed + 1, centred: true);
        }
        ctx.Restore();
    }

    bool IsTakenByWord(double angle, double reach) => words.Any(word => Geometry.Distance(Geometry.OnCircle(centre, outer, angle), (word.X, word.Y)) < word.R + reach);

    void Diamonds()
    {
        const int Count = 20;
        const double HalfWidth = 0.028;
        double reach = 14 * unit;
        Ink.Use(ctx, Ink.Stroke(79, circle.BorderInk), 0.95);
        for (int i = 0; i < Count; i++)
        {
            double angle = 2 * Math.PI * (i + 0.5) / Count;
            if (IsTakenByWord(angle, reach)) continue;
            Fill([Geometry.OnCircle(centre, outer + reach, angle), Geometry.OnCircle(centre, outer, angle + HalfWidth),
                Geometry.OnCircle(centre, outer - reach, angle), Geometry.OnCircle(centre, outer, angle - HalfWidth)]);
        }
    }

    void Bramble()
    {
        const int Waves = 16;
        double amplitude = 7 * unit, thorn = 11 * unit;
        Ink.Use(ctx, Ink.Stroke(82, circle.BorderInk), 0.9);
        Wave(Waves, amplitude);
        for (int i = 0; i < Waves; i++)
        {
            double outerCrest = 2 * Math.PI * (i + 0.25) / Waves, innerCrest = 2 * Math.PI * (i + 0.75) / Waves;
            if (!IsTakenByWord(outerCrest, amplitude + thorn)) Thorn(outer + amplitude - 2 * unit, thorn, outerCrest);
            if (!IsTakenByWord(innerCrest, amplitude + thorn)) Thorn(outer - amplitude + 2 * unit, -thorn, innerCrest);
        }
    }

    void Wave(int waves, double amplitude)
    {
        const int Steps = 720;
        ctx.LineWidth = Width(2.2);
        ctx.NewPath();
        bool isDrawing = false;
        for (int i = 0; i <= Steps; i++)
        {
            double angle = 2 * Math.PI * i / Steps;
            if (IsTakenByWord(angle, amplitude + 3 * unit))
            {
                if (isDrawing) ctx.Stroke();
                isDrawing = false;
                continue;
            }
            var (x, y) = Geometry.OnCircle(centre, outer + amplitude * Math.Sin(angle * waves), angle);
            if (isDrawing) ctx.LineTo(x, y);
            else ctx.MoveTo(x, y);
            isDrawing = true;
        }
        if (isDrawing) ctx.Stroke();
    }

    void Thorn(double radius, double height, double angle) =>
        Fill([Geometry.OnCircle(centre, radius, angle - 0.03), Geometry.OnCircle(centre, radius + height, angle + 0.045), Geometry.OnCircle(centre, radius, angle + 0.03)]);

    void Fill(IReadOnlyList<(double X, double Y)> corners)
    {
        ctx.NewPath();
        foreach (var (x, y) in corners) ctx.LineTo(x, y);
        ctx.ClosePath();
        ctx.Fill();
    }
}
