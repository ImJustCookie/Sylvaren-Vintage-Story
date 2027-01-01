using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.FloorCircle;

public static class RunePanelPainter
{
    public const double RuneRadius = 0.36;

    const double PanelSize = 256, Corner = 0.12;

    public static void Draw(Context target, double size, Figure figure, int place, RuneInks inks, Drag? drag, bool removing, (double X, double Y) cursor, bool hasCross, bool isLocked)
    {
        double c = size / 2, r = size * RuneRadius;
        Ink.Pixelated(target, size, Ink.PixelSize(size / PanelSize, Ink.PanelGrain), ctx =>
        {
            int seed = RunePainter.PlaceSeed(place);
            RunePainter.DrawRune(ctx, c, c, r, 0, figure, r * 0.07 * Ink.Weight, seed, LetterCircle.Guides, inks);
            if (hasCross) Cross(ctx, size, seed);
            if (isLocked || drag is not { Dots.Count: > 0 }) return;
            Ink.Use(ctx, removing ? Ink.Erase : Ink.Highlight, 0.85);
            ctx.LineWidth = r * 0.06 * Ink.Weight;
            foreach (var (a, b) in drag.Strokes()) RunePainter.DrawStroke(ctx, c, c, r, 0, a, b, seed, ownColour: false);
            var (x, y) = Layout.Rosette((c, c), r, 0, drag.Dots[^1]);
            ctx.NewPath();
            ctx.MoveTo(x, y);
            ctx.LineTo(cursor.X, cursor.Y);
            ctx.Stroke();
        });
        if (isLocked) Shade(target, size);
    }

    public static bool IsOnCross(double x, double y, double size) => x > size * (1 - Corner) && y < size * Corner;

    static void Shade(Context target, double size)
    {
        target.SetSourceRGBA(0.2, 0.2, 0.2, 0.6);
        target.Rectangle(0, 0, size, size);
        target.Fill();
    }

    static void Cross(Context ctx, double size, int seed)
    {
        double left = size * (1 - Corner * 0.75), right = size * (1 - Corner * 0.25), top = size * Corner * 0.25, bottom = size * Corner * 0.75;
        var rng = new Random(Hand.Seed(seed, 13));
        Ink.Use(ctx, Ink.Chalk, Ink.Guide);
        ctx.LineWidth = size * 0.012 * Ink.Weight;
        ctx.NewPath();
        Ink.TraceHandLine(ctx, left, top, right, bottom, rng);
        ctx.Stroke();
        ctx.NewPath();
        Ink.TraceHandLine(ctx, right, top, left, bottom, rng);
        ctx.Stroke();
    }
}
