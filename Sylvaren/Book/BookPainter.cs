using System;
using System.Collections.Generic;
using Cairo;
using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;

namespace Sylvaren.Book;

public sealed record ContentsLine(string Name, string Folio, bool Selected);

public sealed record SpellPage(string Name, string Riddle, IReadOnlyList<(string Code, Figure Figure)> Runes, bool Solved, string Note, int? Caret);

public readonly record struct Area(double X, double Y, double W, double H)
{
    public bool Contains(double x, double y) => x >= X && x < X + W && y >= Y && y < Y + H;
}

// sizes in book pixels, 2 to a texel of the art
public static class BookPainter
{
    public const double Width = 888, Top = 58, Height = Top + 632;
    public const int Rows = 10;
    const double Grain = 2, LeftX = 70, LeftW = 304, RightX = 490, RightW = 334, ListY = Top + 120, Row = 44;
    const double RuneSize = 52, RuneRow = RuneSize + 36, NotesY = Top + 452, NoteLine = 22;
    const string Title = "Almendra", Body = "Lora";

    public static readonly Area Back = new(50, Top + 570, 52, 30), Next = new(Width - 102, Top + 570, 52, 30), Notes = new(RightX - 10, NotesY - 6, RightW + 20, 122);

    static readonly Ink.Colour inkColour = new(0x2a / 255.0, 0x1e / 255.0, 0x28 / 255.0), accent = new(0x7a / 255.0, 0x3e / 255.0, 0x6e / 255.0),
        label = new(0xe9 / 255.0, 0xdd / 255.0, 0xce / 255.0);
    const double Muted = 0.72;

    public static Area RowArea(int row) => new(LeftX - 10, ListY + row * Row, LeftW + 20, Row);

    public static void Draw(Context ctx, BookArt art, string spells, string notes, string noNotes, IReadOnlyList<ContentsLine> contents, SpellPage page, bool back, bool next)
    {
        Blit(ctx, art.Ribbon, Width - 200, 0);
        Text(ctx, spells, Width - 200 + art.Ribbon.Width, 27, Body, 16, label, 1, align: 0.5);
        Blit(ctx, art.Book, 0, Top);

        Heading(ctx, spells, LeftX, Top + 50, 30);
        Blit(ctx, art.Vine, LeftX, Top + 94);
        for (int i = 0; i < contents.Count; i++) ContentsRow(ctx, contents[i], RowArea(i));

        Heading(ctx, page.Name, RightX, Top + 50, 30);
        Blit(ctx, art.Vine, RightX, Top + 94);
        Blit(ctx, page.Solved ? art.Seal : art.Imprint, RightX + RightW - 40, Top + 44);
        double riddleEnd = Riddle(ctx, page.Riddle, Top + 130);
        if (page.Solved) Runes(ctx, page.Runes, riddleEnd + 40);

        Heading(ctx, notes, RightX, NotesY, 20);
        if (page.Note.Length == 0 && page.Caret == null) Text(ctx, noNotes, RightX, NotesY + 28, Body, 16, inkColour, 0.35, italic: true);
        else Note(ctx, page.Note, page.Caret);

        if (back) Blit(ctx, art.Back, Back.X + 10, Back.Y + 10);
        if (next) Blit(ctx, art.Next, Next.X + 10, Next.Y + 10);
    }

    public static int NoteLines(string text)
    {
        using var surface = new ImageSurface(Format.Argb32, 1, 1);
        using var ctx = new Context(surface);
        Font(ctx, Body, 16, italic: true);
        return Lines(ctx, text, _ => RightW).Count;
    }

    static void ContentsRow(Context ctx, ContentsLine line, Area row)
    {
        if (line.Selected)
        {
            ctx.Rectangle(row.X, row.Y, row.W, row.H);
            Ink.Use(ctx, accent, 0.15);
            ctx.Fill();
        }
        double y = row.Y + 10;
        double name = line.Selected
            ? Initial(ctx, line.Name, LeftX, y, Body, 20)
            : Text(ctx, line.Name, LeftX, y, Body, 20, inkColour, Muted);
        double folio = Text(ctx, line.Folio, LeftX + LeftW, y, Body, 18, inkColour, line.Selected ? 1 : Muted, italic: true, align: 1);
        Ink.Use(ctx, inkColour, 0.3);
        for (double x = LeftX + name + 10; x < LeftX + LeftW - folio - 8; x += 8) ctx.Rectangle(x, row.Y + 28, Grain, Grain);
        ctx.Fill();
    }

    static void Heading(Context ctx, string text, double x, double y, double size)
    {
        if (text.Length == 0) return;
        double initial = Text(ctx, text[..1], x, y, Title, size, accent, 1, bold: true);
        Text(ctx, text[1..], x + initial, y, Title, size, inkColour, 1);
    }

    static double Initial(Context ctx, string text, double x, double y, string face, double size)
    {
        if (text.Length == 0) return 0;
        double initial = Text(ctx, text[..1], x, y, face, size, accent, 1, bold: true);
        return initial + Text(ctx, text[1..], x + initial, y, face, size, inkColour, 1);
    }

    // the big initial sits beside the first two lines; returns where the riddle ends
    static double Riddle(Context ctx, string riddle, double y)
    {
        if (riddle.Length == 0) return y;
        double cap = Text(ctx, riddle[..1], RightX, y - 10, Title, 56, accent, 1, bold: true) + 8;
        Font(ctx, Body, 20, italic: true);
        string rest = riddle[1..];
        var lines = Lines(ctx, rest, i => RightW - (i < 2 ? cap : 0));
        for (int i = 0; i < lines.Count; i++)
            Text(ctx, rest[lines[i].Start..lines[i].End], RightX + (i < 2 ? cap : 0), y + i * 28, Body, 20, inkColour, 0.9, italic: true);
        return y + Math.Max(2, lines.Count) * 28;
    }

    // rows of four, centred
    static void Runes(Context ctx, IReadOnlyList<(string Code, Figure Figure)> runes, double y)
    {
        double cell = RightW / 4;
        for (int i = 0; i < runes.Count; i++)
        {
            int row = i / 4, inRow = Math.Min(4, runes.Count - row * 4);
            double cx = RightX + (RightW - inRow * cell) / 2 + (i % 4 + 0.5) * cell, top = y + row * RuneRow;
            var figure = runes[i].Figure;
            int seed = RunePainter.PlaceSeed(i);
            ctx.Save();
            ctx.Translate(Math.Round(cx - RuneSize / 2), Math.Round(top));
            Ink.Pixelated(ctx, RuneSize, Grain, c =>
            {
                c.PushGroup();
                RunePainter.DrawRune(c, RuneSize / 2, RuneSize / 2, RuneSize * 0.4, 0, figure, 3, seed, LetterCircle.Bold);
                using var drawn = c.PopGroup();
                Ink.Use(c, inkColour, 1);
                c.Mask(drawn);
            });
            ctx.Restore();
            Text(ctx, runes[i].Code, cx, top + RuneSize + 6, Body, 16, accent, 1, italic: true, align: 0.5);
        }
    }

    static void Note(Context ctx, string text, int? caret)
    {
        Font(ctx, Body, 16, italic: true);
        var lines = Lines(ctx, text, _ => RightW);
        double top = NotesY + 28;
        for (int i = 0; i < lines.Count; i++)
            Text(ctx, text[lines[i].Start..lines[i].End], RightX, top + i * NoteLine, Body, 16, inkColour, 0.8, italic: true);
        if (caret is not int at) return;
        int line = lines.FindIndex(l => at >= l.Start && at <= l.End);
        if (line < 0) line = lines.Count - 1;
        Font(ctx, Body, 16, italic: true);
        double x = RightX + ctx.TextExtents(text[lines[line].Start..at]).XAdvance;
        ctx.Rectangle(Math.Round(x), top + line * NoteLine + 2, Grain, 18);
        Ink.Use(ctx, inkColour, 0.8);
        ctx.Fill();
    }

    // where each line starts and ends in the text, broken at spaces and newlines to fit
    static List<(int Start, int End)> Lines(Context ctx, string text, Func<int, double> width)
    {
        var lines = new List<(int Start, int End)>();
        int start = 0;
        while (true)
        {
            int end = start;
            while (end < text.Length && text[end] != '\n')
            {
                int next = text.IndexOfAny([' ', '\n'], end + 1);
                if (next < 0) next = text.Length;
                if (end > start && ctx.TextExtents(text[start..next]).XAdvance > width(lines.Count)) break;
                end = next;
            }
            lines.Add((start, end));
            if (end >= text.Length) return lines;
            start = end + 1;
        }
    }

    static void Font(Context ctx, string face, double size, bool italic = false, bool bold = false)
    {
        ctx.SelectFontFace(face, italic ? FontSlant.Italic : FontSlant.Normal, bold ? FontWeight.Bold : FontWeight.Normal);
        ctx.SetFontSize(size);
    }

    // y is the top of the line; align 0 left, 0.5 centre, 1 right; returns the width
    static double Text(Context ctx, string text, double x, double y, string face, double size, Ink.Colour colour, double alpha,
        bool italic = false, bool bold = false, double align = 0)
    {
        Font(ctx, face, size, italic, bold);
        double width = ctx.TextExtents(text).XAdvance;
        ctx.MoveTo(x - width * align, y + ctx.FontExtents.Ascent);
        Ink.Use(ctx, colour, alpha);
        ctx.ShowText(text);
        return width;
    }

    static void Blit(Context ctx, ImageSurface image, double x, double y)
    {
        ctx.Save();
        ctx.Translate(x, y);
        ctx.Scale(Grain, Grain);
        ctx.SetSourceSurface(image, 0, 0);
        using (var pattern = (SurfacePattern)ctx.GetSource()) pattern.Filter = Filter.Nearest;
        ctx.Paint();
        ctx.Restore();
    }
}
