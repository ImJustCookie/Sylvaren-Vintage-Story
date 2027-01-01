using Sylvaren.Core.Book;

namespace Sylvaren.Tests.Core.Book;

public class FolioTests
{
    [Theory]
    [InlineData(0, "i")]
    [InlineData(1, "iii")]
    [InlineData(2, "v")]
    [InlineData(4, "ix")]
    [InlineData(20, "xli")]
    public void SpellsSitOnOddPages(int spell, string folio) => Assert.Equal(folio, Folio.RightPageOf(spell));

    [Theory]
    [InlineData(4, "iv")]
    [InlineData(14, "xiv")]
    [InlineData(49, "xlix")]
    [InlineData(1994, "mcmxciv")]
    public void Roman(int n, string roman) => Assert.Equal(roman, Folio.Roman(n));
}
