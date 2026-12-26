using System;
using System.Collections.Generic;
using System.Linq;
using ProtoBuf;
using Sylvaren.Core.Book;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace Sylvaren.Book;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class BookNote
{
    public string Rune = "";
    public string Spell = "";
    public string Text = "";
}

// kept on the player: solved spells and their runes, the runes' figures, notes per spell and per rune
public static class SpellBook
{
    public const string Key = "sylvaren:book";

    public static ITreeAttribute? Of(Entity player) => player.WatchedAttributes.GetTreeAttribute(Key);

    public static IReadOnlyList<string> Solved(ITreeAttribute? book, string spell) =>
        (book?.GetTreeAttribute("solved") as TreeAttribute)?.GetStringArray(spell) ?? [];

    public static Figure? FigureOf(ITreeAttribute? book, string rune) =>
        book?.GetTreeAttribute("runes")?.GetTreeAttribute(rune) is { } figure ? new Figure((ushort)figure.GetInt("strokes"), (uint)figure.GetInt("marks")) : null;

    public static IEnumerable<string> Known(ITreeAttribute? book) =>
        book?.GetTreeAttribute("runes") is { } runes ? runes.Select(rune => rune.Key).Order(StringComparer.Ordinal) : [];

    public static string NoteOf(ITreeAttribute? book, string spell) => book?.GetTreeAttribute("notes")?.GetString(spell) ?? "";

    public static string RuneNoteOf(ITreeAttribute? book, string rune) => book?.GetTreeAttribute("runenotes")?.GetString(rune) ?? "";

    public static void Solve(IServerPlayer player, Spell spell, IReadOnlyList<string> variant, WorldScript script)
    {
        var book = Book(player.Entity);
        var solved = (TreeAttribute)book.GetOrAddTreeAttribute("solved");
        solved.SetStringArray(spell.Code, [.. spell.InOrder(Solved(book, spell.Code).Concat(variant))]);
        foreach (var code in variant) WriteFigure(book, code, script);
        player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    public static void Learn(IServerPlayer player, string code, WorldScript script)
    {
        WriteFigure(Book(player.Entity), code, script);
        player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    public static void Forget(IServerPlayer player)
    {
        Book(player.Entity).RemoveAttribute("runes");
        player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    // an update may have dropped a rune or changed a spell since this player last came
    public static void Refresh(IServerPlayer player, WorldScript script)
    {
        if (Of(player.Entity) is not { } book) return;
        bool changed = false;
        foreach (var code in Known(book).ToList())
        {
            bool exists = Rune.All.Any(rune => rune.Code == code);
            if (exists && FigureOf(book, code) == script.FigureOf(code)) continue;
            changed = true;
            if (exists) WriteFigure(book, code, script);
            else
            {
                book.GetTreeAttribute("runes").RemoveAttribute(code);
                book.GetTreeAttribute("runenotes")?.RemoveAttribute(code);
            }
        }
        if (book.GetTreeAttribute("solved") is { } solved)
            foreach (var code in solved.Select(spell => spell.Key).ToList())
            {
                if (Spell.All.FirstOrDefault(spell => spell.Code == code)?.IsSolvedBy(Solved(book, code)) == true) continue;
                changed = true;
                solved.RemoveAttribute(code);
            }
        if (changed) player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    static void WriteFigure(ITreeAttribute book, string code, WorldScript script)
    {
        var figure = script.FigureOf(code);
        var rune = book.GetOrAddTreeAttribute("runes").GetOrAddTreeAttribute(code);
        rune.SetInt("strokes", figure.Strokes);
        rune.SetInt("marks", unchecked((int)figure.Marks));
    }

    public static void Write(IServerPlayer player, BookNote note)
    {
        if (note.Rune is null || note.Spell is null || note.Text is null || !Note.Fits(note.Text)) return;
        var book = Book(player.Entity);
        if (note.Rune.Length > 0)
        {
            if (FigureOf(book, note.Rune) == null) return;
            book.GetOrAddTreeAttribute("runenotes").SetString(note.Rune, note.Text);
        }
        else
        {
            if (!Spell.All.Any(s => s.Code == note.Spell)) return;
            book.GetOrAddTreeAttribute("notes").SetString(note.Spell, note.Text);
        }
        player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    static ITreeAttribute Book(Entity player) => player.WatchedAttributes.GetOrAddTreeAttribute(Key);
}
