using Sylvaren.Core.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;

namespace Sylvaren.Tests.Core.Circles;

public class CircleTests
{
    static Circle Written()
    {
        var circle = new Circle();
        circle.SetFigure(Layout.Heart, default(Figure).With(0, 1).WithMark(2, Mark.Ring));
        circle.SetFigure(3, default(Figure).With(4, Figure.Middle));
        circle.AddLine(3, Layout.Heart);
        return circle;
    }

    [Fact]
    public void ANewCircleIsBlank() => Assert.True(new Circle().IsBlank);

    [Fact]
    public void ALineJoinsTwoPlacesOnce()
    {
        var circle = new Circle();
        Assert.True(circle.AddLine(2, 5));
        Assert.False(circle.AddLine(5, 2));
        Assert.True(circle.HasLine(5, 2));
        Assert.Single(circle.Lines);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(-1, 2)]
    [InlineData(2, Layout.Places)]
    public void ALineNeedsTwoRealPlaces(int a, int b) => Assert.False(new Circle().AddLine(a, b));

    [Fact]
    public void LinesComeOff()
    {
        var circle = Written();
        Assert.True(circle.RemoveLine(Layout.Heart, 3));
        Assert.Empty(circle.Lines);
    }

    [Fact]
    public void ACircleSurvivesBeingSaved()
    {
        var circle = Written();
        var loaded = Circle.FromBytes(circle.ToBytes());
        for (int place = 0; place < Layout.Places; place++) Assert.Equal(circle.FigureAt(place), loaded.FigureAt(place));
        Assert.Equal(circle.Lines, loaded.Lines);
    }

    [Fact]
    public void BrokenBytesGiveABlankCircle()
    {
        var bytes = Written().ToBytes();
        Assert.True(Circle.FromBytes(bytes[..10]).IsBlank);
        Assert.True(Circle.FromBytes([]).IsBlank);

        bytes[^5] = 200; // last line's second place
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    [Fact]
    public void ARuneStartsAtSizeOne() => Assert.Equal(1, new Circle().SizeAt(4));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void SizesGoFromOneToThree(int size, bool changed) => Assert.Equal(changed, new Circle().SetSize(2, size));

    [Fact]
    public void TheTriggerGoesRoundBothWays()
    {
        var circle = new Circle();
        Assert.Equal(Trigger.Now, circle.Trigger);
        circle.CycleTrigger(backwards: true);
        Assert.Equal(Trigger.Step, circle.Trigger);
        circle.CycleTrigger(backwards: false);
        Assert.Equal(Trigger.Now, circle.Trigger);
    }

    [Fact]
    public void SizesAndTriggerSurviveBeingSaved()
    {
        var circle = Written();
        circle.SetSize(3, 3);
        circle.Trigger = Trigger.Approach;
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(3, loaded.SizeAt(3));
        Assert.Equal(1, loaded.SizeAt(Layout.Heart));
        Assert.Equal(Trigger.Approach, loaded.Trigger);
    }

    [Fact]
    public void AnUnknownTriggerGivesABlankCircle()
    {
        var bytes = Written().ToBytes();
        bytes[0] = 9;
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    [Fact]
    public void AChosenSpellSurvivesBeingSaved()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [new Anchor(Layout.Heart, 0, 2), new Anchor(5, 3, 0)]);
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal("kindledspirit", loaded.Spell);
        Assert.Equal(circle.Anchors, loaded.Anchors);
        Assert.Equal(circle.Lines, loaded.Lines);
    }

    [Fact]
    public void CirclesSavedBeforeSpellsStillLoad()
    {
        var circle = Written();
        var older = circle.ToBytes()[..^(15 + InkBytes(circle))];
        var loaded = Circle.FromBytes(older);
        Assert.Null(loaded.Spell);
        Assert.Equal(circle.Lines, loaded.Lines);
        Assert.Equal(circle.FigureAt(Layout.Heart), loaded.FigureAt(Layout.Heart));
    }

    [Fact]
    public void ClearingTheSpellDropsItsAnchors()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", [new Anchor(1, 0, 0)]);
        circle.Choose(null, [new Anchor(1, 0, 0)]);
        Assert.Null(circle.Spell);
        Assert.Empty(circle.Anchors);
    }

    [Fact]
    public void ABrokenAnchorGivesABlankCircle()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [new Anchor(1, 0, 9)]);
        Assert.Null(Circle.FromBytes(circle.ToBytes()).Spell);
    }

    [Fact]
    public void AFreshCircleHoldsOnlyWhatTheSpellGave()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", [new Anchor(3, 0, 1)]);
        circle.SetFigure(3, default(Figure).With(0, 1));
        Assert.True(circle.IsFresh);
        Assert.True(circle.IsAnchored(3));
        circle.SetFigure(4, default(Figure).With(0, 1));
        Assert.False(circle.IsFresh);
    }

    [Fact]
    public void CastsAndArmingSurviveBeingSaved()
    {
        var circle = Written();
        circle.Choose("kindledspirit", []);
        circle.Spend();
        circle.Arm();
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(1, loaded.Casts);
        Assert.True(loaded.Armed);
    }

    [Fact]
    public void TheGapAndTheAuthorSurviveBeingSaved()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [], 5, "witch");
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(5, loaded.Gap);
        Assert.Equal("witch", loaded.Author);
    }

    [Fact]
    public void CirclesSavedBeforeGapsStillLoad()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [], 5, "witch");
        var loaded = Circle.FromBytes(circle.ToBytes()[..^(7 + InkBytes(circle))]);
        Assert.Equal("kindledspirit", loaded.Spell);
        Assert.Equal(0, loaded.Gap);
        Assert.Equal("", loaded.Author);
    }

    [Fact]
    public void ACircleWithoutASpellHasNoAuthor()
    {
        var circle = new Circle();
        circle.Choose(null, [], 3, "witch");
        Assert.Equal("", circle.Author);
    }

    [Fact]
    public void ARuneIsWrittenUprightAndLaidTurned()
    {
        var written = default(Figure).With(0, 1).WithMark(2, Mark.Ring);
        var circle = new Circle();
        circle.SetFigure(3, written.Turned(2), 2);
        Assert.Equal(written.Turned(2), circle.FigureAt(3));
        Assert.Equal(written, circle.WrittenAt(3));
    }

    [Fact]
    public void TurnsSurviveBeingSaved()
    {
        var written = default(Figure).With(0, 1);
        var circle = new Circle();
        circle.SetFigure(3, written.Turned(-1), -1);
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(5, loaded.TurnAt(3));
        Assert.Equal(written, loaded.WrittenAt(3));
    }

    [Fact]
    public void CirclesSavedBeforeTurnsStillLoad()
    {
        var circle = Written();
        circle.Spend();
        var loaded = Circle.FromBytes(circle.ToBytes()[..^(11 + InkBytes(circle))]);
        Assert.Equal(1, loaded.Casts);
        Assert.Equal(circle.FigureAt(3), loaded.WrittenAt(3));
    }

    [Fact]
    public void ABrokenTurnGivesABlankCircle()
    {
        var circle = Written();
        var bytes = circle.ToBytes();
        // the last turn, before the gap, the author and the inks
        bytes[^(3 + InkBytes(circle))] = Figure.RingDots;
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    [Fact]
    public void CirclesSavedBeforeCastsStillLoad()
    {
        var circle = Written();
        circle.Choose("kindledspirit", [new Anchor(3, 0, 1)]);
        var loaded = Circle.FromBytes(circle.ToBytes()[..^(11 + InkBytes(circle))]);
        Assert.Equal("kindledspirit", loaded.Spell);
        Assert.Equal(0, loaded.Casts);
        Assert.False(loaded.Armed);
    }

    [Fact]
    public void SpendingDisarmsAndChoosingStartsOver()
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", []);
        circle.Arm();
        circle.Spend();
        Assert.False(circle.Armed);
        Assert.Equal(1, circle.Casts);
        circle.Choose("kindledspirit", []);
        Assert.Equal(0, circle.Casts);
    }

    static int InkBytes(Circle circle) => Layout.Places * (Figure.StrokeCount + Figure.Dots) + circle.Lines.Count + 3;

    static readonly ChalkInk blue = new(true, ChalkColour.Blue), red = new(false, ChalkColour.Red);

    [Fact]
    public void OnlyTheGivenStrokesAndMarksTakeTheInk()
    {
        var circle = new Circle();
        circle.InkStrokes(3, 0b101, blue);
        circle.InkMarks(3, 0b10, red);
        Assert.Equal(blue, circle.StrokeInk(3, 0));
        Assert.Equal(ChalkInk.Old, circle.StrokeInk(3, 1));
        Assert.Equal(blue, circle.StrokeInk(3, 2));
        Assert.Equal(red, circle.MarkInk(3, 1));
        Assert.Equal(ChalkInk.Old, circle.MarkInk(3, 0));
        Assert.Equal(ChalkInk.Old, circle.StrokeInk(4, 0));
    }

    [Fact]
    public void TurningARuneKeepsItsInks()
    {
        var written = default(Figure).With(0, 1);
        var circle = new Circle();
        circle.SetFigure(3, written, 0);
        circle.InkStrokes(3, 1 << Figure.StrokeIndex(0, 1)!.Value, blue);
        circle.SetFigure(3, written.Turned(2), 2);
        Assert.Equal(blue, circle.StrokeInk(3, Figure.StrokeIndex(0, 1)!.Value));
    }

    [Fact]
    public void ALineKeepsTheInkItWasDrawnWithUntilRubbedOut()
    {
        var circle = new Circle();
        circle.AddLine(1, 4, blue);
        Assert.Equal(blue, circle.LineInk(4, 1));
        circle.RemoveLine(1, 4);
        circle.AddLine(1, 4, red);
        Assert.Equal(red, circle.LineInk(1, 4));
    }

    [Fact]
    public void InksSurviveBeingSaved()
    {
        var circle = Written();
        circle.InkStrokes(Layout.Heart, 0b11, blue);
        circle.InkMarks(Layout.Heart, 0b1, red);
        var (a, b) = circle.Lines.First();
        circle.RemoveLine(a, b);
        circle.AddLine(a, b, red);
        circle.BorderInk = blue;
        circle.SeamInk = red;
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.Equal(blue, loaded.StrokeInk(Layout.Heart, 1));
        Assert.Equal(red, loaded.MarkInk(Layout.Heart, 0));
        Assert.Equal(red, loaded.LineInk(a, b));
        Assert.Equal(blue, loaded.BorderInk);
        Assert.Equal(red, loaded.SeamInk);
    }

    [Fact]
    public void CirclesSavedBeforeInksAreOldChalk()
    {
        var circle = Written();
        circle.InkStrokes(Layout.Heart, 0b1, blue);
        circle.BorderInk = blue;
        var loaded = Circle.FromBytes(circle.ToBytes()[..^InkBytes(circle)]);
        Assert.Equal(circle.Lines, loaded.Lines);
        Assert.Equal(ChalkInk.Old, loaded.StrokeInk(Layout.Heart, 0));
        Assert.Equal(ChalkInk.Old, loaded.BorderInk);
        Assert.Equal(ChalkInk.Old, loaded.LineInk(circle.Lines.First().A, circle.Lines.First().B));
    }

    [Fact]
    public void AnUnknownInkGivesABlankCircle()
    {
        var bytes = Written().ToBytes();
        bytes[^1] = 0x80 | 40;
        Assert.True(Circle.FromBytes(bytes).IsBlank);
    }

    static readonly Figure line = default(Figure).With(0, 1);

    static int Bit(int a, int b) => 1 << Figure.StrokeIndex(a, b)!.Value;

    [Fact]
    public void WritingInksOnlyTheNewStrokesAndMarks()
    {
        var circle = new Circle();
        circle.Write(3, line, 0, 0, blue);
        int chalk = circle.Write(3, line.With(1, 2).WithMark(4, Mark.Dot), 0, Bit(1, 2), red);
        Assert.Equal(2, chalk);
        Assert.Equal(blue, circle.StrokeInk(3, Figure.StrokeIndex(0, 1)!.Value));
        Assert.Equal(red, circle.StrokeInk(3, Figure.StrokeIndex(1, 2)!.Value));
        Assert.Equal(red, circle.MarkInk(3, 4));
    }

    [Fact]
    public void TracingAStrokeAgainInAnotherInkRecoloursItForOneChalk()
    {
        var circle = new Circle();
        circle.Write(3, line, 0, 0, blue);
        Assert.Equal(1, circle.Write(3, line, 0, Bit(0, 1), red));
        Assert.Equal(red, circle.StrokeInk(3, Figure.StrokeIndex(0, 1)!.Value));
        Assert.Equal(0, circle.Write(3, line, 0, Bit(0, 1), red));
    }

    [Fact]
    public void WritingTurnedLaysTheRuneTurned()
    {
        var circle = new Circle();
        circle.Write(3, line, 2, 0, blue);
        Assert.Equal(line.Turned(2), circle.FigureAt(3));
        Assert.Equal(line, circle.WrittenAt(3));
        Assert.Equal(blue, circle.StrokeInk(3, Figure.StrokeIndex(0, 1)!.Value));
    }

    [Fact]
    public void ARuneOfOnlyMarksTakesTheirInk()
    {
        var circle = new Circle();
        circle.Write(3, default(Figure).WithMark(4, Mark.Ring), 2, 0, blue);
        Assert.Equal(blue, circle.RuneInk(3));
    }

    [Fact]
    public void AMovedRuneKeepsItsInkTurnAndSize()
    {
        var circle = new Circle();
        circle.Write(3, line.WithMark(4, Mark.Dot), 2, 0, blue);
        circle.SetSize(3, 2);
        Assert.True(circle.Move(3, 7));
        Assert.True(circle.FigureAt(3).IsEmpty);
        Assert.Equal(1, circle.SizeAt(3));
        Assert.Equal(line.WithMark(4, Mark.Dot), circle.WrittenAt(7));
        Assert.Equal(2, circle.TurnAt(7));
        Assert.Equal(2, circle.SizeAt(7));
        Assert.Equal(blue, circle.StrokeInk(7, 0, 1));
        Assert.Equal(blue, circle.MarkInk(7, 4));
    }

    [Fact]
    public void ARuneMovedOntoAnotherTradesPlaces()
    {
        var circle = new Circle();
        circle.Write(3, line, 0, 0, blue);
        circle.Write(7, line.With(1, 2), 1, 0, red);
        Assert.True(circle.Move(3, 7));
        Assert.Equal(line, circle.WrittenAt(7));
        Assert.Equal(line.With(1, 2), circle.WrittenAt(3));
        Assert.Equal(red, circle.StrokeInk(3, 1, 2));
    }

    [Fact]
    public void MovingARuneRubsOutOnlyItsLines()
    {
        var circle = Written();
        circle.AddLine(1, 2);
        circle.AddLine(1, 7);
        Assert.True(circle.Move(3, 7));
        Assert.Equal([(1, 2)], circle.Lines);
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(4, 5)]
    [InlineData(3, Layout.Places)]
    [InlineData(-1, 3)]
    [InlineData(3, 6)]
    [InlineData(6, 3)]
    public void OnlyAWrittenRuneMovesAndNeverAnAnchor(int from, int to)
    {
        var circle = new Circle();
        circle.Choose("kindledspirit", [new Anchor(6, 0, 0)]);
        circle.SetFigure(3, line);
        circle.SetFigure(6, line);
        Assert.False(circle.Move(from, to));
        Assert.Equal(line, circle.FigureAt(3));
    }

    [Fact]
    public void AMeditationCircleStaysOneWhenSaved()
    {
        var circle = new Circle();
        circle.Choose(Circle.Meditation, []);
        circle.Tilt = 37;
        var loaded = Circle.FromBytes(circle.ToBytes());
        Assert.True(loaded.IsMeditation);
        Assert.Equal(37, loaded.Tilt);
        Assert.False(new Circle().IsMeditation);
    }

    [Fact]
    public void ATiltPastAnEighthOfATurnIsRefused()
    {
        var bytes = new Circle().ToBytes();
        bytes[^1] = 45;
        Assert.Equal(0, Circle.FromBytes(bytes).Tilt);
    }

    [Fact]
    public void ATurnedRuneFindsTheInkOfItsLaidStrokesAndMarks()
    {
        var circle = new Circle();
        circle.Write(3, line.WithMark(1, Mark.Dot), 2, 0, blue);
        Assert.Equal(blue, circle.LaidStrokeInk(3, 2, 3));
        Assert.Equal(blue, circle.LaidMarkInk(3, 3));
        Assert.Equal(ChalkInk.Old, circle.LaidMarkInk(3, 1));
    }

    [Fact]
    public void ARuneIsRingedInItsMostUsedInk()
    {
        var circle = new Circle();
        circle.Write(3, line.With(1, 2).With(2, 3), 0, 0, blue);
        circle.Write(3, line.With(1, 2).With(2, 3), 0, Bit(0, 1), red);
        Assert.Equal(blue, circle.RuneInk(3));
    }
}
