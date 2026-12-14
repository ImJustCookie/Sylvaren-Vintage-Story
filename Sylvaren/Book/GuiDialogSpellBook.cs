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
    bool writing;

    public override string? ToggleKeyCombinationCode => null;

    public override bool PrefersUngrabbedMouse => true;

    public GuiDialogSpellBook(ICoreClientAPI capi) : base(capi)
    {
        art = new BookArt(capi);
        var dialog = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
        bookBounds = ElementBounds.Fixed(0, 0, BookPainter.Width, BookPainter.Height);
        dialog.WithChild(bookBounds);
        SingleComposer = capi.Gui.CreateCompo("sylvaren-spellbook", dialog).AddDynamicCustomDraw(bookBounds, Draw, "book").Compose();
        note.Set(Stored(Spell));
    }

    Spell Spell => Spell.All[selected];

    // the server's copy may not be back yet
    string Stored(Spell spell) => sent.TryGetValue(spell.Code, out var text) ? text : SpellBook.NoteOf(SpellBook.Of(capi.World.Player.Entity), spell.Code);

    void Draw(Context ctx, ImageSurface surface, ElementBounds bounds)
    {
        double scale = bounds.InnerWidth / BookPainter.Width;
        ctx.Scale(scale, scale);
        var book = SpellBook.Of(capi.World.Player.Entity);
        int first = selected / BookPainter.Rows * BookPainter.Rows;
        var contents = Spell.All.Skip(first).Take(BookPainter.Rows)
            .Select((spell, i) => new ContentsLine(Lang.Get("sylvaren:spell-" + spell.Code), Folio.Of(first + i), first + i == selected)).ToList();
        var runes = SpellBook.Solved(book, Spell.Code)
            .Select(code => (code, figure: SpellBook.FigureOf(book, code)))
            .Where(r => r.figure != null).Select(r => (r.code, r.figure!.Value)).ToList();
        var page = new SpellPage(Lang.Get("sylvaren:spell-" + Spell.Code), Lang.Get("sylvaren:riddle-" + Spell.Code), runes, runes.Count > 0,
            note.Text, writing ? note.Caret : null);
        BookPainter.Draw(ctx, art, Lang.Get("sylvaren:book-spells"), Lang.Get("sylvaren:book-notes"), Lang.Get("sylvaren:book-notes-empty"),
            contents, page, selected > 0, selected < Spell.All.Count - 1);
    }

    void Redraw() => SingleComposer.GetCustomDraw("book").Redraw();

    void Select(int spell)
    {
        Save();
        selected = spell;
        note.Set(Stored(Spell));
    }

    void Save()
    {
        if (note.Text == Stored(Spell)) return;
        sent[Spell.Code] = note.Text;
        capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(new BookNote { Spell = Spell.Code, Text = note.Text });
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
        writing = BookPainter.Notes.Contains(x, y);
        int first = selected / BookPainter.Rows * BookPainter.Rows;
        int row = Enumerable.Range(0, BookPainter.Rows).FirstOrDefault(r => BookPainter.RowArea(r).Contains(x, y), -1);
        if (row >= 0 && first + row < Spell.All.Count) Select(first + row);
        else if (BookPainter.Back.Contains(x, y) && selected > 0) Select(selected - 1);
        else if (BookPainter.Next.Contains(x, y) && selected < Spell.All.Count - 1) Select(selected + 1);
        Redraw();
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
        if (BookPainter.NoteLines(note.Text) > Note.MaxLines) note.Set(text, caret);
        Redraw();
    }

    public override void OnGuiClosed()
    {
        Save();
        art.Dispose();
        base.OnGuiClosed();
    }
}
