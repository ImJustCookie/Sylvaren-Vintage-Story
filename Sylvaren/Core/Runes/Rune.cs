using System.Collections.Generic;

namespace Sylvaren.Core.Runes;

public enum RuneKind
{
    Thing,
    Deed,
}

public sealed record Rune(string Code, RuneKind Kind, string Role, int Notches)
{
    // only ever append, or worlds lose their runes
    public static readonly IReadOnlyList<Rune> All =
    [
        new("eli", RuneKind.Thing, "subject", 2),
        new("lumin", RuneKind.Thing, "light", 1),
        new("fael", RuneKind.Thing, "light", 2),
        new("luna", RuneKind.Thing, "light", 3),
        new("niraen", RuneKind.Deed, "following", 1),
        new("vasha", RuneKind.Deed, "following", 2),
    ];
}
