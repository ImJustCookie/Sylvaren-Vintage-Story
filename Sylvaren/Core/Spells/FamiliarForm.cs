using System.Collections.Generic;
using System.Linq;

namespace Sylvaren.Core.Spells;

public static class FamiliarForm
{
    static readonly IReadOnlyDictionary<string, string> formByLight = new Dictionary<string, string>
    {
        ["fael"] = "salamander",
        ["lumin"] = "drake",
        ["luna"] = "axolotl",
    };

    public static string? Of(IEnumerable<string?> runes) =>
        runes.Select(r => r is null ? null : formByLight.GetValueOrDefault(r)).FirstOrDefault(f => f != null);
}
