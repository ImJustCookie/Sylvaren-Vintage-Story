using System;
using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Core.Book;
using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace Sylvaren.Book;

public sealed class GuiDialogSpellBook : GuiDialog
{
    readonly BookArt art;
    readonly PageText note = new();
    readonly ElementBounds bookBounds;
    readonly Dictionary<string, string> sent = [];
    int selected;
    bool writing, runesOpen;
    (int X, int Y)? dragFrom;

    // the last three are placeholders until those spells exist
    static readonly string[] pages = [.. Spell.All.Select(spell => spell.Code), "stillwater", "whisperofstone", "moonward"];

    public override string? ToggleKeyCombinationCode => null;

    public override bool PrefersUngrabbedMouse => true;

    public GuiDialogSpellBook(ICoreClientAPI capi) : base(capi)
    {
        art = new BookArt(capi);
        var dialog = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
        bookBounds = ElementBounds.Fixed(0, 0, BookPainter.Width, BookPainter.Height);
        dialog.WithChild(bookBounds);
        SingleComposer = capi.Gui.CreateCompo("sylvaren-spellbook", dialog).AddDynamicCustomDraw(bookBounds, Draw, "book").Compose();
        note.Set(Stored(Code));
    }

    string Code => pages[selected];

    // the server's copy may not be back yet
    string Stored(string code) => sent.TryGetValue(code, out var text) ? text : SpellBook.NoteOf(SpellBook.Of(capi.World.Player.Entity), code);

    void Draw(Context ctx, ImageSurface surface, ElementBounds bounds)
    {
        double scale = bounds.InnerWidth / BookPainter.Width;
        ctx.Scale(scale, scale);
        var book = SpellBook.Of(capi.World.Player.Entity);
        int first = selected / BookPainter.Rows * BookPainter.Rows;
        var contents = pages.Skip(first).Take(BookPainter.Rows)
            .Select((code, i) => new ContentsLine(Lang.Get("sylvaren:spell-" + code), Folio.Of(first + i), first + i == selected)).ToList();
        var runes = SpellBook.Solved(book, Code)
            .Select(code => (code, figure: SpellBook.FigureOf(book, code)))
            .Where(r => r.figure != null).Select(r => (r.code, r.figure!.Value)).ToList();
        var page = new SpellPage(Lang.Get("sylvaren:spell-" + Code), Riddle.Parse(Lang.Get("sylvaren:riddle-" + Code)), runes, runes.Count > 0,
            note.Text, writing ? note.Caret : null);
        var text = new BookText(Lang.Get("sylvaren:book-spells"), Lang.Get("sylvaren:book-runes"), Lang.Get("sylvaren:book-notes"), Lang.Get("sylvaren:book-notes-empty"));
        BookPainter.Draw(ctx, art, text, contents, runesOpen ? null : page, selected > 0, selected < pages.Length - 1);
    }

    void Redraw() => SingleComposer.GetCustomDraw("book").Redraw();

    void Select(int spell)
    {
        Save();
        selected = spell;
        note.Set(Stored(Code));
    }

    void Save()
    {
        if (note.Text == Stored(Code)) return;
        sent[Code] = note.Text;
        capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(new BookNote { Spell = Code, Text = note.Text });
    }

    public override void OnMouseDown(MouseEvent args)
    {
        if (!bookBounds.PointInside(args.X, args.Y))
        {
            base.OnMouseDown(args);
            return;
        }
        args.Handled = true;
        double scale = bookBounds.InnerWidth / BookPainter.Width, x = (args.X - bookBounds.absX) / scale, y = (args.Y - bookBounds.absY) / scale;
        writing = !runesOpen && BookPainter.Notes.Contains(x, y);
        if (BookPainter.Close.Contains(x, y))
        {
            TryClose();
            return;
        }
        if (BookPainter.Move.Contains(x, y)) dragFrom = (args.X, args.Y);
        else if (BookPainter.SpellsRibbon.Contains(x, y)) runesOpen = false;
        else if (BookPainter.RunesRibbon.Contains(x, y)) runesOpen = true;
        else if (!runesOpen) Turn(x, y);
        Redraw();
    }

    void Turn(double x, double y)
    {
        int first = selected / BookPainter.Rows * BookPainter.Rows;
        int row = Enumerable.Range(0, BookPainter.Rows).FirstOrDefault(r => BookPainter.RowArea(r).Contains(x, y), -1);
        if (row >= 0 && first + row < pages.Length) Select(first + row);
        else if (BookPainter.Back.Contains(x, y) && selected > 0) Select(selected - 1);
        else if (BookPainter.Next.Contains(x, y) && selected < pages.Length - 1) Select(selected + 1);
    }

    public override void OnMouseMove(MouseEvent args)
    {
        if (dragFrom is not var (fromX, fromY))
        {
            base.OnMouseMove(args);
            return;
        }
        var bounds = SingleComposer.Bounds;
        bounds.fixedOffsetX += (args.X - fromX) / RuntimeEnv.GUIScale;
        bounds.fixedOffsetY += (args.Y - fromY) / RuntimeEnv.GUIScale;
        bounds.CalcWorldBounds();
        dragFrom = (args.X, args.Y);
        args.Handled = true;
    }

    public override void OnMouseUp(MouseEvent args)
    {
        if (dragFrom == null)
        {
            base.OnMouseUp(args);
            return;
        }
        dragFrom = null;
        args.Handled = true;
    }

    public override void OnKeyDown(KeyEvent args)
    {
        if (!writing || args.KeyCode == (int)GlKeys.Escape)
        {
            base.OnKeyDown(args);
            return;
        }
        args.Handled = true;
        Edit(() => note.Key(args.KeyCode));
    }

    public override void OnKeyPress(KeyEvent args)
    {
        if (!writing)
        {
            base.OnKeyPress(args);
            return;
        }
        args.Handled = true;
        Edit(() => note.Type(args.KeyChar));
    }

    // a line too many on the page is taken back
    void Edit(Action edit)
    {
        var (text, caret) = (note.Text, note.Caret);
        edit();
        if (BookPainter.NoteLines(art.BodyFont, note.Text) > Note.MaxLines) note.Set(text, caret);
        Redraw();
    }

    public override void OnGuiClosed()
    {
        Save();
        base.OnGuiClosed();
    }

    // closed dialogs still get recomposed
    public override void Dispose()
    {
        base.Dispose();
        art.Dispose();
    }
}
