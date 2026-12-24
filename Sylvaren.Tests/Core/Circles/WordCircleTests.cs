using Sylvaren.Core.Circles;

namespace Sylvaren.Tests.Core.Circles;

public class WordCircleTests
{
    [Fact]
    public void AWordCircleBitesTheBorder()
    {
        var (x, y, r) = WordCircle.Place([(100, 0), (140, 0)], 10, (0, 0), border: 200);
        Assert.Equal(0, y, 6);
        Assert.Equal(200 + r * 0.1, x + r, 6);
    }

    [Fact]
    public void HeavierWordsAreBiggerUpToAPoint()
    {
        (double, double)[] runes = [(100, 0), (140, 0)];
        double plain = WordCircle.Place(runes, 10, (0, 0), 200).R;
        Assert.Equal(plain * 1.3, WordCircle.Place(runes, 10, (0, 0), 200, extraWeight: 3).R, 6);
        Assert.Equal(plain * 1.5, WordCircle.Place(runes, 10, (0, 0), 200, extraWeight: 99).R, 6);
        Assert.True(WordCircle.Place([(-150, 0), (150, 0)], 10, (0, 0), 200, extraWeight: 5).R <= 200 * 0.85);
    }

    static Circle Written(params int[] places)
    {
        var circle = new Circle();
        foreach (int place in places) circle.SetFigure(place, default(Sylvaren.Core.Runes.Figure).With(0, 1));
        return circle;
    }

    [Fact]
    public void ABlankCircleHasNoWords() => Assert.Empty(WordCircle.Of(new Circle()));

    [Fact]
    public void RunesJoinedToTheHeartMakeAWord()
    {
        var circle = Written(Layout.Heart, 2, 3);
        circle.AddLine(Layout.Heart, 2);
        circle.AddLine(2, 3);
        var word = Assert.Single(WordCircle.Of(circle));
        Assert.True(Geometry.Distance((word.X, word.Y), (Layout.Centre, Layout.Centre)) + word.R > Layout.InnerRing);
    }

    [Fact]
    public void EachGroupOffTheHeartIsItsOwnWord()
    {
        var circle = Written(Layout.Heart, 1, 5, 7);
        circle.AddLine(Layout.Heart, 1);
        circle.AddLine(Layout.Heart, 5);
        Assert.Equal(2, WordCircle.Of(circle).Count);
    }

    [Fact]
    public void WithoutTheHeartThereIsNoWord()
    {
        var circle = Written(2, 3);
        circle.AddLine(2, 3);
        Assert.Empty(WordCircle.Of(circle));
    }
}
