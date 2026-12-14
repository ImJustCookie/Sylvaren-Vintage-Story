using System;
using System.Collections.Generic;
using Cairo;
using Sylvaren.Core.Book;
using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;

namespace Sylvaren.Book;

public sealed record ContentsLine(string Name, string Folio, bool Selected);

public sealed record BookText(string Spells, string Runes, string Notes, string NoNotes);

public sealed record SpellPage(string Name, Riddle Riddle, IReadOnlyList<(string Code, Figure Figure)> Runes, bool Solved, string Note, int? Caret);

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
    const double RuneSize = 52, RuneRow = RuneSize + 36, NotesY = Top + 452, NoteLine = 22, RiddleLine = 28;

    public static readonly Area RunesRibbon = new(Width - 400, 0, 112, 72), SpellsRibbon = new(Width - 276, 0, 112, 72),
        Move = new(Width - 132, 14, 44, 44), Close = new(Width - 84, 14, 44, 44);
    public static readonly Area Back = new(50, Top + 570, 52, 30), Next = new(Width - 102, Top + 570, 52, 30), Notes = new(RightX - 10, NotesY - 6, RightW + 20, 122);

    static readonly Ink.Colour inkColour = new(0x2a / 255.0, 0x1e / 255.0, 0x28 / 255.0), accent = new(0x7a / 255.0, 0x3e / 255.0, 0x6e / 255.0),
        label = new(0xe9 / 255.0, 0xdd / 255.0, 0xce / 255.0);
    const double Muted = 0.72;

    public static Area RowArea(int row) => new(LeftX - 10, ListY + row * Row, LeftW + 20, Row);

    // page null: the runes tab
    public static void Draw(Context ctx, BookArt art, BookText text, IReadOnlyList<ContentsLine> contents, SpellPage? page, bool back, bool next)
    {
        Ribbon(ctx, art, art.RunesRibbon, RunesRibbon, text.Runes, page == null);
        Ribbon(ctx, art, art.Ribbon, SpellsRibbon, text.Spells, page != null);
        Mark(ctx, art.SmallRibbon, art.Move, Move);
        Mark(ctx, art.SmallRibbon, art.Close, Close);
        Blit(ctx, art.Book, 0, Top);
        Heading(ctx, art.TitleFont, page == null ? text.Runes : text.Spells, LeftX, Top + 50);
        Blit(ctx, art.Vine, LeftX, Top + 94);
        if (page == null) return;
        for (int i = 0; i < contents.Count; i++) ContentsRow(ctx, art.BodyFont, contents[i], RowArea(i));

        Heading(ctx, art.TitleFont, page.Name, RightX, Top + 50);
        Blit(ctx, art.Vine, RightX, Top + 94);
        Blit(ctx, page.Solved ? art.Seal : art.Imprint, RightX + RightW - 40, Top + 44);
        double riddleEnd = Riddle(ctx, art, page.Riddle, Top + 130);
        if (page.Solved) Runes(ctx, art.BodyFont, page.Runes, riddleEnd + 40);

        Heading(ctx, art.BodyFont, text.Notes, RightX, NotesY);
        if (page.Note.Length == 0 && page.Caret == null) Text(ctx, art.BodyFont, text.NoNotes, RightX, NotesY + 28, inkColour, 0.35);
        else Note(ctx, art.BodyFont, page.Note, page.Caret);

        if (back) Blit(ctx, art.Back, Back.X + 10, Back.Y + 10);
        if (next) Blit(ctx, art.Next, Next.X + 10, Next.Y + 10);
    }

    public static int NoteLines(PixelFont font, string text) => Lines(font, text, _ => RightW).Count;

    // the open tab stands taller, the other sinks behind the book
    static void Ribbon(Context ctx, BookArt art, ImageSurface image, Area at, string text, bool open)
    {
        double sunk = open ? 0 : 12;
        Blit(ctx, image, at.X, at.Y + sunk);
        Text(ctx, art.BodyFont, text, at.X + at.W / 2, 22 + sunk, label, open ? 1 : 0.7, align: 0.5);
    }

    static void Mark(Context ctx, ImageSurface ribbon, ImageSurface mark, Area at)
    {
        Blit(ctx, ribbon, at.X, at.Y);
        double x = at.X + (at.W - mark.Width * Grain) / 2, y = at.Y + 26 - mark.Height * Grain / 2;
        Blit(ctx, mark, Math.Round(x / Grain) * Grain, Math.Round(y / Grain) * Grain);
    }

    static void ContentsRow(Context ctx, PixelFont font, ContentsLine line, Area row)
    {
        if (line.Selected)
        {
            ctx.Rectangle(row.X, row.Y, row.W, row.H);
            Ink.Use(ctx, accent, 0.15);
            ctx.Fill();
        }
        double y = row.Y + 10;
        double name = line.Selected ? Initial(ctx, font, line.Name, LeftX, y) : Text(ctx, font, line.Name, LeftX, y, inkColour, Muted);
        double folio = Text(ctx, font, line.Folio, LeftX + LeftW, y, inkColour, line.Selected ? 1 : Muted, align: 1);
        Ink.Use(ctx, inkColour, 0.3);
        for (double x = LeftX + name + 10; x < LeftX + LeftW - folio - 8; x += 8) ctx.Rectangle(x, row.Y + 28, Grain, Grain);
        ctx.Fill();
    }

    static void Heading(Context ctx, PixelFont font, string text, double x, double y) => Initial(ctx, font, text, x, y);

    static double Initial(Context ctx, PixelFont font, string text, double x, double y)
    {
        if (text.Length == 0) return 0;
        double initial = Text(ctx, font, text[..1], x, y, accent, 1);
        return initial + Text(ctx, font, text[1..], x + initial, y, inkColour, 1);
    }

    // the big initial sits beside the first two lines, the words to translate are washed; returns where the riddle ends
    static double Riddle(Context ctx, BookArt art, Riddle riddle, double y)
    {
        var font = art.BodyFont;
        string text = riddle.Text;
        if (text.Length == 0) return y;
        double cap = Text(ctx, art.TitleFont, text[..1], RightX, y - 6, accent, 1, scale: 2) + 8;
        var lines = Lines(font, text, i => RightW - (i < 2 ? cap : 0), 1);
        for (int i = 0; i < lines.Count; i++)
        {
            double x = RightX + (i < 2 ? cap : 0), top = y + i * RiddleLine;
            int at = lines[i].Start;
            while (at < lines[i].End)
            {
                var word = Word(riddle, at);
                int end = Math.Min(lines[i].End, word?.End ?? NextWord(riddle, at));
                string piece = text[at..end];
                if (word != null)
                {
                    ctx.Rectangle(x - 2, top - 1, font.Width(piece) + 4, 26);
                    Ink.Use(ctx, accent, 0.18);
                    ctx.Fill();
                }
                x += Text(ctx, font, piece, x, top, word != null ? accent : inkColour, word != null ? 1 : 0.9);
                at = end;
            }
        }
        return y + Math.Max(2, lines.Count) * RiddleLine;
    }

    static (int Start, int End)? Word(Riddle riddle, int at)
    {
        foreach (var word in riddle.Words)
            if (at >= word.Start && at < word.End) return word;
        return null;
    }

    static int NextWord(Riddle riddle, int at)
    {
        int next = riddle.Text.Length;
        foreach (var word in riddle.Words)
            if (word.Start > at) next = Math.Min(next, word.Start);
        return next;
    }

    // rows of four, centred
    static void Runes(Context ctx, PixelFont font, IReadOnlyList<(string Code, Figure Figure)> runes, double y)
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
            Text(ctx, font, runes[i].Code, cx, top + RuneSize + 4, accent, 1, align: 0.5);
        }
    }

    static void Note(Context ctx, PixelFont font, string text, int? caret)
    {
        var lines = Lines(font, text, _ => RightW);
        double top = NotesY + 28;
        for (int i = 0; i < lines.Count; i++)
            Text(ctx, font, text[lines[i].Start..lines[i].End], RightX, top + i * NoteLine, inkColour, 0.8);
        if (caret is not int at) return;
        int line = lines.FindIndex(l => at >= l.Start && at <= l.End);
        if (line < 0) line = lines.Count - 1;
        double x = RightX + font.Width(text[lines[line].Start..at]);
        ctx.Rectangle(Math.Round(x / Grain) * Grain, top + line * NoteLine, Grain, 20);
        Ink.Use(ctx, inkColour, 0.8);
        ctx.Fill();
    }

    // where each line starts and ends in the text, broken at spaces and newlines to fit
    static List<(int Start, int End)> Lines(PixelFont font, string text, Func<int, double> width, int start = 0)
    {
        var lines = new List<(int Start, int End)>();
        while (true)
        {
            int end = start;
            while (end < text.Length && text[end] != '\n')
            {
                int next = text.IndexOfAny([' ', '\n'], end + 1);
                if (next < 0) next = text.Length;
                if (end > start && font.Width(text[start..next]) > width(lines.Count)) break;
                end = next;
            }
            lines.Add((start, end));
            if (end >= text.Length) return lines;
            start = end + 1;
        }
    }

    // y is the top of the line; align 0 left, 0.5 centre, 1 right; returns the width
    static double Text(Context ctx, PixelFont font, string text, double x, double y, Ink.Colour colour, double alpha, double align = 0, double scale = 1)
    {
        double width = font.Width(text, scale);
        Ink.Use(ctx, colour, alpha);
        font.Draw(ctx, text, Math.Round((x - width * align) / Grain) * Grain, y, scale);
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
