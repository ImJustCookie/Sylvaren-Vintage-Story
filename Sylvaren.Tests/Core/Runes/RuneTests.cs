using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class RuneTests
{
    [Fact]
    public void EveryRuneHasItsOwnCode() => Assert.Equal(Rune.All.Count, Rune.All.Select(r => r.Code).Distinct().Count());

    [Fact]
    public void EveryRuneTakesAtLeastOneLine() => Assert.All(Rune.All, r => Assert.InRange(r.Notches, 1, 3));
}
