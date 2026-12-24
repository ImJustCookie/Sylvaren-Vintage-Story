using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Runes;

public class RuneTests
{
    [Fact]
    public void EveryRuneHasItsOwnCode() => Assert.Equal(Rune.All.Count, Rune.All.Select(r => r.Code).Distinct().Count());
}
