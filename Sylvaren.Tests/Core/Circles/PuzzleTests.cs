using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class PuzzleTests
{
    static PuzzleRune Rune(int? anchor, params int[] marks)
    {
        var figure = default(Figure).WithMark(Figure.Middle, Mark.Ring);
        foreach (int mark in marks) figure = figure.WithMark(mark, Mark.Dot);
        return new PuzzleRune(figure, anchor);
    }

    static Circle Laid(IReadOnlyList<PuzzleRune> runes, Reading reading)
    {
        var circle = new Circle();
        var board = Enumerable.Repeat(-1, Layout.Places).ToArray();
        for (int i = 0; i < runes.Count; i++)
        {
            circle.SetFigure(reading.Places![i], runes[i].Figure);
            board[reading.Places[i]] = i;
        }
        var sizes = Puzzle.SmallestSizes(board, reading.Lines!)!;
        for (int p = 0; p < Layout.Places; p++) if (board[p] >= 0) circle.SetSize(p, sizes[p]);
        foreach (var (a, b) in reading.Lines!)
        {
            Assert.True(Bridges.CanDraw(circle, a, b));
            circle.AddLine(a, b);
        }
        return circle;
    }

    [Fact]
    public void RunesThatCanOnlyGoOneWayAreEasy()
    {
        var reading = Puzzle.Solve([Rune(Layout.Heart, 3, 4), Rune(null, 3), Rune(null, 3)]);
        Assert.Equal(Difficulty.Easy, reading.Difficulty);
        Assert.Equal(4, reading.Score);
        Assert.Equal(0, reading.Guesses);
    }

    [Theory]
    [InlineData(16, Difficulty.Medium, new[] { 1, 5 }, new[] { 3, 4 }, new[] { 2, 3 })]
    [InlineData(33, Difficulty.Hard, new[] { 1, 2 }, new[] { 3, 4 }, new[] { 2, 3 })]
    public void ScoresMatchTheDesignTool(int score, Difficulty difficulty, int[] heart, int[] first, int[] second)
    {
        var reading = Puzzle.Solve([Rune(Layout.Heart, heart), Rune(null, first), Rune(null, second)]);
        Assert.Equal(score, reading.Score);
        Assert.Equal(difficulty, reading.Difficulty);
    }

    [Fact]
    public void ManyDeadEndsMakeItVeryHard()
    {
        var reading = Puzzle.Solve([Rune(Layout.Heart, 1, 2, 5), Rune(null, 3, 4), Rune(null, 2, 3), Rune(null, 2, 3, 4)]);
        Assert.Equal(284, reading.Score);
        Assert.Equal(Difficulty.VeryHard, reading.Difficulty);
    }

    [Fact]
    public void TheAnswerFoundHolds()
    {
        PuzzleRune[] runes = [Rune(Layout.Heart, 1, 2, 5), Rune(null, 3, 4), Rune(null, 2, 3), Rune(null, 2, 3, 4)];
        Assert.Empty(Bridges.Faults(Laid(runes, Puzzle.Solve(runes))));
    }

    [Fact]
    public void AMarkWithNothingToFaceIsImpossible()
    {
        var reading = Puzzle.Solve([Rune(Layout.Heart, 0), Rune(null, 0)]);
        Assert.Equal(Difficulty.Impossible, reading.Difficulty);
        Assert.Null(reading.Places);
    }

    [Theory]
    [InlineData(10, Difficulty.Easy)]
    [InlineData(11, Difficulty.Medium)]
    [InlineData(45, Difficulty.Hard)]
    [InlineData(46, Difficulty.VeryHard)]
    public void ScoresFallIntoBands(int score, Difficulty difficulty) => Assert.Equal(difficulty, Puzzle.Rate(score));
}
