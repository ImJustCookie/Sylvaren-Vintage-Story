using Cairo;
using Sylvaren.Core.Book;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Sylvaren.Tree;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Book;

public sealed class GuiDialogSpellBook : GuiDialog
{
    readonly BookArt art;
    readonly PageText note = new();
    readonly ElementBounds bookBounds;
    readonly Dictionary<(string Rune, string Spell), string> sent = [];
    int selected, spread;
    string? rune;
    bool writing, runesOpen, fromSpell, nameOpen = true;
    (int X, int Y)? dragFrom;

    // the last three are placeholders until those spells exist
    static readonly string[] pages = [.. Spell.All.Select(spell => spell.Code), "stillwater", "whisperofstone", "moonward"];

    public override string? ToggleKeyCombinationCode => null;

    public override bool PrefersUngrabbedMouse => true;

    public GuiDialogSpellBook(ICoreClientAPI capi, float[] tint) : base(capi)
    {
        art = new BookArt(capi, tint);
        var dialog = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
        bookBounds = ElementBounds.Fixed(0, 0, BookPainter.Width, BookPainter.Height);
        dialog.WithChild(bookBounds);
        SingleComposer = capi.Gui.CreateCompo("sylvaren-spellbook", dialog).AddDynamicCustomDraw(bookBounds, Draw, "book").Compose();
    }

    string Code => pages[selected];

    ITreeAttribute? Book => SpellBook.Of(capi.World.Player.Entity);

    (string Rune, string Spell)? NotesOpenOn => nameOpen ? null : runesOpen ? (rune == null ? null : (rune, "")) : ("", Code);

    // the server's copy may not be back yet
    string LatestNote((string Rune, string Spell) at) => sent.TryGetValue(at, out var text) ? text
        : at.Rune.Length > 0 ? SpellBook.RuneNoteOf(Book, at.Rune) : SpellBook.NoteOf(Book, at.Spell);

    List<(string Code, Figure Figure)> Figures(IEnumerable<string> codes) =>
        [.. codes.Select(code => (code, figure: SpellBook.FigureOf(Book, code))).Where(r => r.figure != null).Select(r => (r.code, r.figure!.Value))];

    List<(string Code, Figure Figure)> SpellRunes() => Figures(SpellBook.Solved(Book, Code));

    Riddle SpellRiddle() => Riddle.Parse(Lang.Get("sylvaren:riddle-" + Code));

    string Price() => Spell.All.FirstOrDefault(spell => spell.Code == Code) is { } spell ? Lang.Get("sylvaren:book-price", spell.Price) : "";

    List<string> SpellsWith(string code) => [.. Spell.All.Where(spell => SpellBook.Solved(Book, spell.Code).Contains(code)).Select(spell => spell.Code)];

    void Draw(Context ctx, ImageSurface surface, ElementBounds bounds)
    {
        double scale = bounds.InnerWidth / BookPainter.Width;
        ctx.Scale(scale, scale);
        var text = new BookText(Lang.Get("sylvaren:book-spells"), Lang.Get("sylvaren:book-runes"), Lang.Get("sylvaren:book-notes"),
            Lang.Get("sylvaren:book-notes-empty"), Lang.Get("sylvaren:book-runes-empty"), Lang.Get("sylvaren:book-present-in"));
        int? caret = writing ? note.Caret : null;
        if (nameOpen)
        {
            BookPainter.Frame(ctx, art, text, null, false, true);
            if (Bonds.BondOf(capi.World.Player.Entity) is var (_, name)) BookPainter.Name(ctx, name);
        }
        else if (!runesOpen)
        {
            int first = selected / BookPainter.Rows * BookPainter.Rows;
            var contents = pages.Skip(first).Take(BookPainter.Rows)
                .Select((code, i) => new ContentsLine(Lang.Get("sylvaren:spell-" + code), Folio.RightPageOf(first + i), first + i == selected)).ToList();
            var runes = SpellRunes();
            BookPainter.Frame(ctx, art, text, false, true, selected < pages.Length - 1);
            BookPainter.Spells(ctx, art, text, contents, new SpellPage(Lang.Get("sylvaren:spell-" + Code), SpellRiddle(), Price(), runes, runes.Count > 0, note.Text, caret));
        }
        else if (rune != null && SpellBook.FigureOf(Book, rune) is { } figure)
        {
            BookPainter.Frame(ctx, art, text, true, true, false);
            var spells = SpellsWith(rune).Select(code => Lang.Get("sylvaren:spell-" + code)).ToList();
            BookPainter.Rune(ctx, art, text, new RunePage(rune, figure, spells, note.Text, caret));
        }
        else
        {
            var known = Figures(SpellBook.Known(Book));
            BookPainter.Frame(ctx, art, text, true, spread > 0, (spread + 1) * BookPainter.PerSpread < known.Count);
            BookPainter.RuneList(ctx, art, text, [.. known.Skip(spread * BookPainter.PerSpread).Take(BookPainter.PerSpread)]);
        }
    }

    void Redraw() => SingleComposer.GetCustomDraw("book").Redraw();

    void GoAfterSaving(Action move)
    {
        Save();
        move();
        writing = false;
        note.Set(NotesOpenOn is { } at ? LatestNote(at) : "");
    }

    void Save()
    {
        if (NotesOpenOn is not { } at || note.Text == LatestNote(at)) return;
        sent[at] = note.Text;
        capi.Network.GetChannel(SylvarenModSystem.Channel).SendPacket(new BookNote { Rune = at.Rune, Spell = at.Spell, Text = note.Text });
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
        writing = NotesOpenOn != null && BookPainter.Notes.Contains(x, y);
        if (BookPainter.Close.Contains(x, y))
        {
            TryClose();
            return;
        }
        if (BookPainter.Move.Contains(x, y)) dragFrom = (args.X, args.Y);
        else if (BookPainter.SpellsRibbon.Contains(x, y)) GoAfterSaving(() => runesOpen = nameOpen = false);
        else if (BookPainter.RunesRibbon.Contains(x, y)) GoAfterSaving(() => (runesOpen, nameOpen) = (true, false));
        else if (nameOpen)
        {
            if (BookPainter.Next.Contains(x, y)) GoAfterSaving(() => nameOpen = false);
        }
        else if (!runesOpen) OnSpell(x, y);
        else if (rune != null) OnRune(x, y);
        else OnList(x, y);
        Redraw();
    }

    void OnSpell(double x, double y)
    {
        int first = selected / BookPainter.Rows * BookPainter.Rows;
        int row = Enumerable.Range(0, BookPainter.Rows).FirstOrDefault(r => BookPainter.RowArea(r).Contains(x, y), -1);
        var runes = SpellRunes();
        int hit = Enumerable.Range(0, runes.Count).FirstOrDefault(i => BookPainter.RuneArea(art, SpellRiddle(), i, runes.Count).Contains(x, y), -1);
        if (row >= 0 && first + row < pages.Length) GoAfterSaving(() => selected = first + row);
        else if (hit >= 0) GoAfterSaving(() => (runesOpen, rune, fromSpell) = (true, runes[hit].Code, true));
        else if (BookPainter.Back.Contains(x, y)) GoAfterSaving(() => (selected, nameOpen) = (Math.Max(0, selected - 1), selected == 0));
        else if (BookPainter.Next.Contains(x, y) && selected < pages.Length - 1) GoAfterSaving(() => selected++);
    }

    void OnRune(double x, double y)
    {
        var spells = SpellsWith(rune!);
        int hit = Enumerable.Range(0, spells.Count).FirstOrDefault(i => BookPainter.SpellArea(i).Contains(x, y), -1);
        if (hit >= 0) GoAfterSaving(() => (runesOpen, selected) = (false, Array.IndexOf(pages, spells[hit])));
        else if (BookPainter.Back.Contains(x, y)) GoAfterSaving(() => (runesOpen, rune) = (!fromSpell, null));
    }

    void OnList(double x, double y)
    {
        var known = SpellBook.Known(Book).Skip(spread * BookPainter.PerSpread).Take(BookPainter.PerSpread).ToList();
        int hit = Enumerable.Range(0, known.Count).FirstOrDefault(i => BookPainter.RuneCellArea(i).Contains(x, y), -1);
        if (hit >= 0) GoAfterSaving(() => (rune, fromSpell) = (known[hit], false));
        else if (BookPainter.Back.Contains(x, y) && spread > 0) spread--;
        else if (BookPainter.Next.Contains(x, y) && (spread + 1) * BookPainter.PerSpread < SpellBook.Known(Book).Count()) spread++;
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
        EditIfItFits(() => note.Key(args.KeyCode));
    }

    public override void OnKeyPress(KeyEvent args)
    {
        if (!writing)
        {
            base.OnKeyPress(args);
            return;
        }
        args.Handled = true;
        EditIfItFits(() => note.Type(args.KeyChar));
    }

    void EditIfItFits(Action edit)
    {
        var (text, caret) = (note.Text, note.Caret);
        edit();
        if (BookPainter.NoteLines(art.BodyFont, note.Text) > Note.MaxLines) note.Set(text, caret);
        Redraw();
    }

    // the page is drawn once and kept, so runes learned while it was closed need a fresh draw
    public override void OnGuiOpened()
    {
        base.OnGuiOpened();
        Redraw();
    }

    public override void OnGuiClosed()
    {
        Save();
        writing = false;
        base.OnGuiClosed();
    }

    // closed dialogs still get recomposed
    public override void Dispose()
    {
        base.Dispose();
        art.Dispose();
    }
}
