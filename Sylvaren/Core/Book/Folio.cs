using System.Text;

namespace Sylvaren.Core.Book;

public static class Folio
{
    static readonly (int Value, string Letters)[] numerals =
        [(1000, "m"), (900, "cm"), (500, "d"), (400, "cd"), (100, "c"), (90, "xc"), (50, "l"), (40, "xl"), (10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i")];

    // a spell's page on the right of its spread: i, iii, v...
    public static string Of(int spell) => Roman(2 * spell + 1);

    public static string Roman(int n)
    {
        var text = new StringBuilder();
        foreach (var (value, letters) in numerals)
            for (; n >= value; n -= value) text.Append(letters);
        return text.ToString();
    }
}
