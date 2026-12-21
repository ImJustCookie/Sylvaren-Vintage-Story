using System.Collections.Generic;
using System.Text;

namespace Sylvaren.Core.Book;

// "Kindle a small [light]": the words in brackets each stand for a rune
public sealed record Riddle(string Text, IReadOnlyList<(int Start, int End)> Words)
{
    public static Riddle Parse(string marked)
    {
        var text = new StringBuilder();
        var words = new List<(int Start, int End)>();
        int open = -1;
        foreach (char c in marked)
        {
            if (c == '[' && open < 0) open = text.Length;
            else if (c == ']' && open >= 0)
            {
                words.Add((open, text.Length));
                open = -1;
            }
            else text.Append(c);
        }
        return new Riddle(text.ToString(), words);
    }
}
