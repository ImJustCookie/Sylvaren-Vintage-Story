using System.Linq;

namespace Sylvaren.Core.Book;

public static class Note
{
    public const int MaxLength = 240, MaxLines = 4;

    public static bool Fits(string text) =>
        text.Length <= MaxLength && text.Count(c => c == '\n') < MaxLines && !text.Any(c => char.IsControl(c) && c != '\n');
}
