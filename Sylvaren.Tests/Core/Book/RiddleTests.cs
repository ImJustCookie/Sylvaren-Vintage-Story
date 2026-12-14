using Sylvaren.Core.Book;

namespace Sylvaren.Tests.Core.Book;

public class RiddleTests
{
    [Fact]
    public void BracketsAreTakenOut() => Assert.Equal("Kindle a small light", Riddle.Parse("Kindle a small [light]").Text);

    [Fact]
    public void EachBracketedWordIsKept()
    {
        var riddle = Riddle.Parse("[Kindle] a small [light]");
        Assert.Equal([(0, 6), (15, 20)], riddle.Words);
        Assert.Equal("light", riddle.Text[15..20]);
    }

    [Fact]
    public void APlainRiddleHasNoWords() => Assert.Empty(Riddle.Parse("Kindle a small light").Words);

    [Fact]
    public void AnUnclosedBracketMarksNothing()
    {
        var riddle = Riddle.Parse("a small [light");
        Assert.Equal("a small light", riddle.Text);
        Assert.Empty(riddle.Words);
    }
}
