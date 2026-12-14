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
    public string Spell = "";
    public string Text = "";
}

// kept on the player: solved spells and their runes, the runes' figures, notes per spell
public static class SpellBook
{
    public const string Key = "sylvaren:book";

    public static ITreeAttribute? Of(Entity player) => player.WatchedAttributes.GetTreeAttribute(Key);

    public static IReadOnlyList<string> Solved(ITreeAttribute? book, string spell) =>
        (book?.GetTreeAttribute("solved") as TreeAttribute)?.GetStringArray(spell) ?? [];

    public static Figure? FigureOf(ITreeAttribute? book, string rune) =>
        book?.GetTreeAttribute("runes")?.GetTreeAttribute(rune) is { } figure ? new Figure((ushort)figure.GetInt("strokes"), (uint)figure.GetInt("marks")) : null;

    public static string NoteOf(ITreeAttribute? book, string spell) => book?.GetTreeAttribute("notes")?.GetString(spell) ?? "";

    public static void Solve(IServerPlayer player, Spell spell, IReadOnlyList<string> variant, WorldScript script)
    {
        var book = Book(player.Entity);
        var solved = (TreeAttribute)book.GetOrAddTreeAttribute("solved");
        solved.SetStringArray(spell.Code, [.. spell.InOrder(Solved(book, spell.Code).Concat(variant))]);
        var runes = book.GetOrAddTreeAttribute("runes");
        foreach (var code in variant)
        {
            var figure = script.FigureOf(code);
            var rune = runes.GetOrAddTreeAttribute(code);
            rune.SetInt("strokes", figure.Strokes);
            rune.SetInt("marks", unchecked((int)figure.Marks));
        }
        player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    public static void Write(IServerPlayer player, BookNote note)
    {
        if (note.Spell is null || note.Text is null || !Spell.All.Any(s => s.Code == note.Spell) || !Note.Fits(note.Text)) return;
        Book(player.Entity).GetOrAddTreeAttribute("notes").SetString(note.Spell, note.Text);
        player.Entity.WatchedAttributes.MarkPathDirty(Key);
    }

    static ITreeAttribute Book(Entity player) => player.WatchedAttributes.GetOrAddTreeAttribute(Key);
}
