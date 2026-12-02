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
        new("lumin", RuneKind.Thing, "light"),
        new("fael", RuneKind.Thing, "light"),
        new("luna", RuneKind.Thing, "light"),
        new("niraen", RuneKind.Deed, "following"),
        new("vasha", RuneKind.Deed, "following"),
        new("orin", RuneKind.Thing, "form"),
    ];
}
