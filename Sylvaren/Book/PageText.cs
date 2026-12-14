using System;
using Sylvaren.Core.Book;
using Vintagestory.API.Client;

namespace Sylvaren.Book;

// written straight on the page: the game's text fields come with their own dark box
public sealed class PageText
{
    public string Text { get; private set; } = "";
    public int Caret { get; private set; }

    public void Set(string text, int? caret = null)
    {
        Text = text;
        Caret = caret ?? text.Length;
    }

    public bool Key(int keyCode)
    {
        switch (keyCode)
        {
            case (int)GlKeys.BackSpace when Caret > 0:
                Text = Text.Remove(--Caret, 1);
                return true;
            case (int)GlKeys.Delete when Caret < Text.Length:
                Text = Text.Remove(Caret, 1);
                return true;
            case (int)GlKeys.Left:
                Caret = Math.Max(0, Caret - 1);
                return true;
            case (int)GlKeys.Right:
                Caret = Math.Min(Text.Length, Caret + 1);
                return true;
            case (int)GlKeys.Home:
                Caret = Text.LastIndexOf('\n', Math.Max(0, Caret - 1)) + 1;
                return true;
            case (int)GlKeys.End:
                int end = Text.IndexOf('\n', Caret);
                Caret = end < 0 ? Text.Length : end;
                return true;
            case (int)GlKeys.Enter or (int)GlKeys.KeypadEnter:
                Type('\n');
                return true;
            default:
                return keyCode is (int)GlKeys.BackSpace or (int)GlKeys.Delete;
        }
    }

    public void Type(char c)
    {
        if (char.IsControl(c) && c != '\n') return;
        string typed = Text.Insert(Caret, c.ToString());
        if (Note.Fits(typed)) Set(typed, Caret + 1);
    }
}
