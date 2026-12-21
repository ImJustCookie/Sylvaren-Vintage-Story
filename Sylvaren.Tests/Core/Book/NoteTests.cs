using Sylvaren.Core.Book;

namespace Sylvaren.Tests.Core.Book;

public class NoteTests
{
    [Fact]
    public void AnEmptyNoteFits() => Assert.True(Note.Fits(""));

    [Fact]
    public void AFewLinesFit() => Assert.True(Note.Fits("by the old oak\nfael from the hearth\nthree candles\nat dusk"));

    [Fact]
    public void TooManyLinesDoNot() => Assert.False(Note.Fits("a\nb\nc\nd\ne"));

    [Fact]
    public void TooLongDoesNot() => Assert.False(Note.Fits(new string('a', Note.MaxLength + 1)));

    [Fact]
    public void TheLongestFits() => Assert.True(Note.Fits(new string('a', Note.MaxLength)));

    [Theory]
    [InlineData("\t")]
    [InlineData("\r")]
    [InlineData("\u0007")]
    public void ControlCharactersDoNot(string c) => Assert.False(Note.Fits("oak" + c));
}
