namespace Sylvaren.Core.Runes;

public sealed record Rune(string Code, string Role)
{
    // only ever append, or worlds lose their runes
    public static readonly IReadOnlyList<Rune> All =
    [
        new("eli", "subject"),
        new("fael", "light"),
        new("luna", "light"),
        new("niraen", "following"),
        new("thal", "dark"),
        new("silva", "trees"),
        new("daelen", "plants"),
        new("avaen", "water"),
    ];
}
