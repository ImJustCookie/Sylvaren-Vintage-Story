using System.Collections.Generic;

namespace Sylvaren.Core.Runes;

public enum RuneKind
{
    Thing,
    Deed,
}

public sealed record Rune(string Code, RuneKind Kind, string Role)
{
    // only ever append, or worlds lose their runes
    public static readonly IReadOnlyList<Rune> All =
    [
        new("eli", RuneKind.Thing, "subject"),
        new("fael", RuneKind.Thing, "light"),
        new("luna", RuneKind.Thing, "light"),
        new("niraen", RuneKind.Deed, "following"),
        new("thal", RuneKind.Thing, "dark"),
        new("silva", RuneKind.Thing, "trees"),
        new("daelen", RuneKind.Thing, "plants"),
        new("avaen", RuneKind.Thing, "water"),
    ];
}
