using Cairo;
using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Spells;

namespace Sylvaren.FloorCircle;

public readonly record struct CircleView(int? Selected, int? LinkingFrom, int LinkingMark, bool Removing, (double X, double Y) Cursor, bool Guides,
    (double From, double To)? TracedSeam = null, bool IsKindling = false, int? MovingFrom = null);

public sealed class CirclePainter
{
    public const double CanvasSize = 448;

    const double Rim = 0.88, WearOnRim = 0.6, WearBeforeLastCast = 0.8;
    const double SigilReach = 0.44;

    readonly Context ctx;
    readonly Circle circle;
    readonly CircleView view;
    readonly double size, unit, pixel, scale;
    readonly int? landing;

    CirclePainter(Context ctx, double size, double pixel, Circle circle, CircleView view)
    {
        (this.ctx, this.size, this.pixel, this.circle, this.view) = (ctx, size, pixel, circle, view);
        (unit, scale) = (size / CanvasSize, size / Layout.Size);
        if (view.MovingFrom is int moving && Layout.PlaceAt(view.Cursor.X / scale, view.Cursor.Y / scale) is int under && circle.CanMove(moving, under)) landing = under;
    }

    public static void Draw(Context target, double size, Circle circle, CircleView view)
    {
        double pixel = Ink.PixelSize(size / CanvasSize, Ink.CanvasGrain);
        double wear = Spell.WornOut(circle) ? 1 : Spell.Of(circle) is { } spell ? WearBeforeLastCast * circle.Casts / spell.Uses : 0;
        Ink.Pixelated(target, size, pixel, ctx => new CirclePainter(ctx, size, pixel, circle, view).Draw(),
            wear > 0 ? (x, y) => Geometry.Distance((x, y), (0.5, 0.5)) * 2 > Rim ? wear * WearOnRim : wear : null);
    }

    public static bool IsOnBorder(double x, double y, double size)
    {
        double fromCentre = Geometry.Distance((x, y), (size / 2, size / 2)) / size;
        return fromCentre >= BorderPainter.Inner - 0.03 && fromCentre <= 0.5;
    }

    void Draw()
    {
        ctx.PushGroup();
        if (circle.IsMeditation) Sigil();
        else Border();
        Lines();
        if (view.LinkingFrom is int from) LineBeingDrawn(from);
        ClearUnderRunes();
        ctx.PopGroupToSource();
        ctx.Paint();
        for (int place = 0; place < Layout.Places; place++)
        {
            if (place == view.MovingFrom) EmptyPlace(CentreOf(place));
            if (IsWritten(place)) Rune(place);
            else if (view.Guides) EmptyPlace(At(place));
            else continue;
            Highlight(place);
        }
    }

    double Width(double width) => Math.Max(width * unit * Ink.Weight, pixel);

    bool IsWritten(int place) => !circle.FigureAt(place).IsEmpty;

    bool IsDoubled(int place) => circle.SizeAt(place) >= Layout.MaxSize;

    double RadiusOf(int place) => Layout.LetterRadius(circle.SizeAt(place)) * scale;

    (double X, double Y) At(int place) => place == view.MovingFrom ? view.Cursor : CentreOf(place);

    (double X, double Y) CentreOf(int place) => Scaled(Layout.PlaceCentre(place));

    (double X, double Y) MarkOf(int place, int dot) => Scaled(Layout.DotCentre(place, dot, circle.SizeAt(place)));

    (double X, double Y) Scaled((double X, double Z) at) => (at.X * scale, at.Z * scale);

    void Border()
    {
        var words = WordCircle.Of(circle).Select(word => (word.X * scale, word.Y * scale, word.R * scale, word.Runes)).ToList();
        bool isOpen = circle.Spell != null && !circle.Armed && !view.IsKindling;
        new BorderPainter(ctx, size, pixel, circle, words).Draw(isOpen, view.TracedSeam);
    }

    void Sigil()
    {
        (double, double) centre = (size / 2, size / 2);
        var rng = new Random(Hand.Seed(circle.SigilTilt, 5));
        ctx.LineWidth = Width(4);
        for (int side = 0; side < 8; side++)
        {
            double from = circle.SigilTilt + side % 2 * 45 + side / 2 * 90;
            var (ax, ay) = Geometry.OnCircle(centre, size * SigilReach, from * Math.PI / 180);
            var (bx, by) = Geometry.OnCircle(centre, size * SigilReach, (from + 90) * Math.PI / 180);
            Ink.Use(ctx, Ink.Stroke(side + 1, circle.BorderInk), 0.9);
            ctx.NewPath();
            Ink.TraceHandLine(ctx, ax, ay, bx, by, rng);
            ctx.Stroke();
        }
    }

    void Lines()
    {
        ctx.LineWidth = Width(2.8);
        foreach (var (a, b) in circle.Lines)
        {
            if (a == view.MovingFrom || b == view.MovingFrom) continue;
            int seed = Hand.Seed(RunePainter.PlaceSeed(a), RunePainter.PlaceSeed(b));
            var colour = a == view.Selected || b == view.Selected ? Ink.Highlight : Ink.Stroke(seed, circle.LineInk(a, b));
            RunePainter.DrawLink(ctx, MarkOf(a, Bridges.MarkTowards(a, b)), MarkOf(b, Bridges.MarkTowards(b, a)), seed, colour);
        }
    }

    void LineBeingDrawn(int from)
    {
        Ink.Use(ctx, view.Removing ? Ink.Erase : Ink.Highlight, 0.8);
        RunePainter.DrawLink(ctx, view.Removing ? At(from) : MarkOf(from, view.LinkingMark), view.Cursor, null);
    }

    void ClearUnderRunes()
    {
        ctx.Operator = Operator.Clear;
        for (int place = 0; place < Layout.Places; place++)
            if (IsWritten(place)) Ink.FillCircle(ctx, At(place).X, At(place).Y, RadiusOf(place) * (IsDoubled(place) ? 1.2 : 1.05));
        ctx.Operator = Operator.Over;
    }

    void EmptyPlace((double X, double Y) at)
    {
        Ink.Use(ctx, Ink.Chalk, Ink.Guide);
        Ink.StrokeCircle(ctx, at.X, at.Y, Layout.RuneRadius * scale, Width(1.5));
    }

    void Rune(int place)
    {
        var (x, y) = At(place);
        double r = RadiusOf(place), rotation = Layout.Rotation(place == view.MovingFrom ? landing ?? place : place);
        var figure = circle.FigureAt(place);
        var inks = new RuneInks((a, b) => circle.LaidStrokeInk(place, a, b), dot => circle.LaidMarkInk(place, dot), circle.MainInkOfRune(place));
        int seed = RunePainter.PlaceSeed(place);
        void Written() => RunePainter.DrawRune(ctx, x, y, r, rotation, figure, Math.Max(Layout.RuneRadius * scale * 0.09 * Ink.Weight, pixel), seed, LetterCircle.Bold, inks);
        if (circle.IsAnchored(place)) RunePainter.DrawInDisc(ctx, x, y, r, rotation, figure, Ink.Stroke(Hand.Seed(seed, 17), inks.Ring), Written);
        else
        {
            Written();
            if (IsDoubled(place)) SecondRing(x, y, r, Hand.Seed(seed, 11), inks.Ring);
        }
    }

    void SecondRing(double x, double y, double r, int seed, ChalkInk ink)
    {
        Ink.Use(ctx, Ink.Stroke(seed, ink), 0.9);
        Ink.StrokeCircle(ctx, x, y, r * 1.12, Width(1.3), seed);
    }

    void Highlight(int place)
    {
        bool isSelected = place == view.Selected;
        if (!isSelected && !IsHinted(place)) return;
        var (x, y) = At(place);
        Ink.Use(ctx, !isSelected && view.LinkingFrom != null && view.Removing ? Ink.Erase : Ink.Highlight, isSelected ? 0.9 : 0.45);
        Ink.StrokeCircle(ctx, x, y, (IsWritten(place) ? RadiusOf(place) : Layout.RuneRadius * scale) * 1.4, Width(isSelected ? 2 : 1.5));
    }

    bool IsHinted(int place)
    {
        if (place == landing) return true;
        if (view.LinkingFrom is int from)
            return view.Removing ? circle.HasLine(from, place) : Bridges.MarkTowards(from, place) == view.LinkingMark && Bridges.CanDraw(circle, from, place);
        return view.MovingFrom == null && view.Selected is int selected && circle.HasLine(selected, place);
    }
}
